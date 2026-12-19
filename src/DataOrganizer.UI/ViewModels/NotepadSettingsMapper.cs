using DataOrganizer.Documents.Editor.Helpers;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// Carries the notepad tabs between their settings and the tabs themselves.
/// </summary>
internal static class NotepadSettingsMapper
{
	#region Methods
	/// <summary>
	/// Returns settings for the files of the texts in the order of the kept ones, each under the name its file has now;
	/// the files the kept settings do not list go last in alphabetical order with no state of their own, and the settings
	/// of a file that is not there are dropped.
	/// </summary>
	public static NotepadTabSettings[] Arrange(
		IEnumerable<string> fileNames,
		IEnumerable<NotepadTabSettings?>? tabs)
	{
		List<string> unlisted = [.. fileNames];

		List<NotepadTabSettings> files = [];

		// Settings that cannot be read, of a file that is gone, or of a file taken by earlier settings give no tab.
		foreach (NotepadTabSettings? tab in tabs ?? [])
		{
			if (tab is null || FindFileName(unlisted, tab.FileName) is not { } fileName)
			{
				continue;
			}

			unlisted.Remove(fileName);

			files.Add(tab with
			{
				FileName = fileName
			});
		}

		return
		[
			.. files,
			.. unlisted
				.Order(StringComparer.CurrentCultureIgnoreCase)
				.Select(static x => new NotepadTabSettings
				{
					EditorState = null,
					FileName = x,
					Split = null
				})
		];
	}

	/// <summary>
	/// Returns the settings that keep the tabs in their order, with the file of the selected one.
	/// </summary>
	public static NotepadViewSettings Create(IEnumerable<NotepadTabViewModel> tabs, NotepadTabViewModel? selectedTab)
	{
		return new()
		{
			SelectedTabFileName = selectedTab?.FileName,
			Tabs = [.. tabs.Select(CreateTabSettings)]
		};
	}

	/// <summary>
	/// Returns a tab of a file with the editor state and the split kept in its settings, if any; the text is read later,
	/// in the encoding kept with them. A share of the split outside 0 and 1 splits the tab in the middle.
	/// </summary>
	public static NotepadTabViewModel CreateTab(
		string fileName,
		string name,
		NotepadTabSettings? settings,
		IDocumentText document,
		ISyntaxRegistry syntaxRegistry)
	{
		NotepadTabViewModel tab = new(document, fileName, name);

		if (settings?.Split is { } split)
		{
			// A new editor starts with the share of the middle.
			if (split is > 0.0 and < 1.0)
			{
				tab.Editor.SplitShare = split;
			}

			tab.Editor.IsSplit = true;
		}

		if (settings?.EditorState is not { } state)
		{
			return tab;
		}

		EditorStateMapper.Apply(tab.Editor, state, syntaxRegistry);

		// Reading no bytes gives the tab the kept encoding, which its text is read in later.
		tab
			.Editor
			.Codec
			.Read([], state.Encoding);

		return tab;
	}

	/// <summary>
	/// Returns the name of <paramref name="fileNames" /> that stands for <paramref name="fileName" />: the same name, or
	/// else the same name in another case, as of a file renamed outside the app; <c>null</c> when there is none.
	/// </summary>
	public static string? FindFileName(IReadOnlyList<string> fileNames, string? fileName)
	{
		return fileNames.FirstOrDefault(x => x == fileName)
			?? fileNames.FirstOrDefault(x => string.Equals(x, fileName, StringComparison.OrdinalIgnoreCase));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the settings that keep a tab: the file of its text, the state of its editor with the encoding of the text,
	/// and its split.
	/// </summary>
	private static NotepadTabSettings CreateTabSettings(NotepadTabViewModel tab)
	{
		DocumentEditorViewModel editor = tab.Editor;

		return new()
		{
			EditorState = EditorStateMapper.Create(editor, editor.Codec.Encoding, isEncrypted: false),
			FileName = tab.FileName,
			Split = editor.IsSplit ? editor.SplitShare : null
		};
	}
	#endregion
}
