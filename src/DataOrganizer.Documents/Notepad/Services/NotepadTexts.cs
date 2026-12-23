using DataOrganizer.Documents.Editor.Helpers;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace DataOrganizer.Documents.Notepad.Services;

/// <inheritdoc cref="INotepadTexts" />
internal sealed class NotepadTexts : INotepadTexts
{
	#region Data
	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <summary>
	/// Tabs whose last write failed, so that a failure is told once rather than after every pause in typing.
	/// </summary>
	private readonly HashSet<INotepadTab> _failedWrites = [];

	/// <inheritdoc cref="INotepadFileNames" />
	private readonly INotepadFileNames _fileNames;

	/// <summary>
	/// Tabs whose texts are written back after each pause in typing, with the subscriptions to the changes of their texts.
	/// </summary>
	private readonly Dictionary<INotepadTab, IDisposable> _followedTabs = [];

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="INotepadTextFiles" />
	private readonly INotepadTextFiles _textFiles;

	/// <inheritdoc cref="ITypingPauseFactory" />
	private readonly ITypingPauseFactory _typingPauseFactory;

	/// <summary>
	/// Pauses in typing that the changed texts of the tabs still wait for.
	/// </summary>
	private readonly Dictionary<INotepadTab, ITypingPause> _typingPauses = [];
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NotepadTexts" /> class.
	/// </summary>
	public NotepadTexts(
		IDispatcherAccessor dispatcher,
		INotepadFileNames fileNames,
		INotepadTextFiles textFiles,
		INotificationService notification,
		ITypingPauseFactory typingPauseFactory)
	{
		_dispatcher = dispatcher;

		_fileNames = fileNames;

		_notification = notification;

		_textFiles = textFiles;

		_typingPauseFactory = typingPauseFactory;
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="IDocumentText.Changed" /> handler of a tab: puts the write of the changed text off until typing pauses.
	/// </summary>
	private void Document_Changed(INotepadTab tab)
	{
		if (!_typingPauses.TryGetValue(tab, out ITypingPause? typingPause))
		{
			typingPause = _typingPauseFactory.Create(() => WriteWaiting(tab));

			_typingPauses[tab] = typingPause;
		}

		typingPause.Restart();
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Erase(INotepadTab tab)
	{
		if (tab.IsReadOnly)
		{
			return;
		}

		_textFiles.Erase(tab.FileName);
	}

	/// <inheritdoc />
	public void Follow(INotepadTab tab)
	{
		tab
			.Editor
			.RefreshEncoding();

		StartFollowing(tab);

		// The empty text gives the tab its file at once.
		WriteText(tab);
	}

	/// <inheritdoc />
	public void Forget(INotepadTab tab)
	{
		if (_followedTabs.Remove(tab, out IDisposable? subscription))
		{
			subscription.Dispose();
		}

		StopWaiting(tab);

		_failedWrites.Remove(tab);
	}

	/// <inheritdoc />
	public void Load(INotepadTab tab)
	{
		// A link is not read, so that nothing reaches the file it points to.
		if (_textFiles.IsLink(tab.FileName))
		{
			CloseForEditing(tab, _notification.ShowWarningSnackbar, Strings.TabFileIsLinkFormat);

			return;
		}

		if (_textFiles.Read(tab.FileName) is not { } contents)
		{
			CloseForEditing(tab, _notification.ShowErrorSnackbar, Strings.TabFileCannotBeOpenedFormat);

			return;
		}

		IEncodedDocument editor = tab.Editor;

		// The text is read in the encoding of the tab, UTF-8 unless the settings keep another one.
		string text = editor.Codec.Read(contents, editor.Codec.Encoding) ?? ReadAsLatin1(tab, contents);

		tab.IsReadOnly = false;

		editor.ReplaceText(text);

		StartFollowing(tab);
	}

	/// <inheritdoc />
	public void Rename(INotepadTab tab, string name)
	{
		string fileName = _fileNames.GetFileName(name);

		if (fileName != tab.FileName && !_textFiles.Rename(tab.FileName, fileName))
		{
			string message = string.Format(
				CultureInfo.CurrentCulture,
				Strings.TabNotRenamedFormat,
				tab.Name);

			_notification.ShowErrorSnackbar(message, SnackbarHostIdentifiers.Notepad);

			return;
		}

		// The file goes first, so a write after the change of the name finds the text in its new file.
		tab.FileName = fileName;

		tab.Name = name;
	}

	/// <inheritdoc />
	public void WritePending()
	{
		// A written text leaves the pauses, so they are listed before the first write.
		INotepadTab[] tabs = [.. _typingPauses.Keys];

		foreach (INotepadTab tab in tabs)
		{
			WriteWaiting(tab);
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Leaves a tab whose file is not opened empty and closed for editing, with its file as it is until it is read again,
	/// and tells why in the notepad.
	/// </summary>
	private void CloseForEditing(
		INotepadTab tab,
		Action<string, string> show,
		string messageFormat)
	{
		tab.IsReadOnly = true;

		string message = string.Format(
			CultureInfo.CurrentCulture,
			messageFormat,
			tab.Name);

		PostToNotepad(show, message);
	}

	/// <summary>
	/// Returns the bytes of the text of a tab in its encoding; a text that the encoding cannot hold is kept in UTF-8 from
	/// then on, where a lone surrogate becomes the replacement character.
	/// </summary>
	private byte[] EncodeText(INotepadTab tab)
	{
		IEncodedDocument editor = tab.Editor;

		string text = editor
			.Document
			.Text;

		if (editor.Codec.Encode(text, out string? missingCharacter) is { } contents)
		{
			return contents;
		}

		byte[] utf8 = Encoding
			.UTF8
			.GetBytes(text);

		if (editor.Codec.Encoding == Encoding.UTF8.WebName)
		{
			return utf8;
		}

		string message = string.Format(
			CultureInfo.CurrentCulture,
			Strings.CharacterNotInEncodingSavedInUtf8Format,
			missingCharacter,
			editor.Codec.EncodingName);

		_notification.ShowWarningSnackbar(message, SnackbarHostIdentifiers.Notepad);

		// The text takes UTF-8 as it is read back from its bytes.
		editor
			.Codec
			.Read(utf8, Encoding.UTF8.WebName);

		// A change of the editor writes the settings, so they name UTF-8 before the text is written in it.
		editor.RefreshEncoding();

		return utf8;
	}

	/// <summary>
	/// Shows a message in the snackbar of the notepad once its window is loaded.
	/// </summary>
	private void PostToNotepad(Action<string, string> show, string message)
	{
		// The snackbar of the window takes messages only once the window is loaded, which comes before the background.
		// Stryker disable once Statement : the post only carries a notification, which the run ignores
		_dispatcher.Post(() => show(message, SnackbarHostIdentifiers.Notepad), UiPriority.Background);
	}

	/// <summary>
	/// Returns the text of bytes that are no text in ISO-8859-1, which reads every byte as a character and writes it back
	/// the same, so the bytes stay the user's to read and edit; the user is told.
	/// </summary>
	private string ReadAsLatin1(INotepadTab tab, byte[] contents)
	{
		DocumentCodec codec = tab.Editor.Codec;

		// ISO-8859-1 is in the list of every system and decodes any bytes.
		string text = codec.Read(contents, Encoding.Latin1.WebName) ?? throw new UnreachableException();

		string message = string.Format(
			CultureInfo.CurrentCulture,
			Strings.TabFileDoesNotLookLikeTextFormat,
			tab.Name,
			codec.EncodingName);

		PostToNotepad(_notification.ShowWarningSnackbar, message);

		return text;
	}

	/// <summary>
	/// Gives the file of a tab the name the tab shows, as for a file read with white space at the edges of its name, without
	/// a name or with the extension in another case; a file that cannot be renamed keeps its name until the next write.
	/// </summary>
	private void RenameFileAfterTab(INotepadTab tab)
	{
		string fileName = _fileNames.GetFileName(tab.Name);

		if (fileName == tab.FileName || !_textFiles.Rename(tab.FileName, fileName))
		{
			return;
		}

		tab.FileName = fileName;
	}

	/// <summary>
	/// Writes the text of a tab back after each pause in typing.
	/// </summary>
	private void StartFollowing(INotepadTab tab)
	{
		_followedTabs[tab] = tab
			.Editor
			.Document
			.Changed
			.Subscribe(_ => Document_Changed(tab));
	}

	/// <summary>
	/// Drops the pause in typing that the text of a tab waits for, if any.
	/// </summary>
	private void StopWaiting(INotepadTab tab)
	{
		if (_typingPauses.Remove(tab, out ITypingPause? typingPause))
		{
			typingPause.Dispose();
		}
	}

	/// <summary>
	/// Writes the text of a tab to the disk, in the file of the name the tab shows once that file can be named so.
	/// </summary>
	private void WriteText(INotepadTab tab)
	{
		// The file is renamed with a written text only, so a file the user does not edit stays as it is.
		RenameFileAfterTab(tab);

		if (_textFiles.Write(tab.FileName, EncodeText(tab)))
		{
			_failedWrites.Remove(tab);

			return;
		}

		if (!_failedWrites.Add(tab))
		{
			return;
		}

		string message = string.Format(
			CultureInfo.CurrentCulture,
			Strings.TabTextNotSavedFormat,
			tab.Name);

		_notification.ShowErrorSnackbar(message, SnackbarHostIdentifiers.Notepad);
	}

	/// <summary>
	/// Writes the text of a tab that waits for a pause in typing, which ends the wait.
	/// </summary>
	private void WriteWaiting(INotepadTab tab)
	{
		StopWaiting(tab);

		WriteText(tab);
	}
	#endregion
}
