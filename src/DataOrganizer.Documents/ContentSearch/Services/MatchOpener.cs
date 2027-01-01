using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Properties;
using Serilog;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <inheritdoc cref="IMatchOpener" />
internal sealed class MatchOpener : IMatchOpener
{
	#region Data
	/// <inheritdoc cref="IEditorTargetRecorder" />
	private readonly IEditorTargetRecorder _editorTargets;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INoteCipher" />
	private readonly INoteCipher _noteCipher;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="ISessionHierarchy" />
	private readonly ISessionHierarchy _sessionHierarchy;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="MatchOpener" /> class.
	/// </summary>
	public MatchOpener(
		IEditorTargetRecorder editorTargets,
		ILogger logger,
		IMessenger messenger,
		INoteCipher noteCipher,
		INotificationService notification,
		ISessionHierarchy sessionHierarchy)
	{
		_editorTargets = editorTargets;

		_logger = logger;

		_messenger = messenger;

		_noteCipher = noteCipher;

		_notification = notification;

		_sessionHierarchy = sessionHierarchy;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Open(FileDto file, EditorTargetBase target)
	{
		if (!CanOpen(file))
		{
			return;
		}

		if (file.IsExecuting)
		{
			_notification.ShowWarningSnackbar($"{Strings.OpenedInTheOperatingSystem}: {QuoteBuilder.Build(file.Name)}");

			return;
		}

		_editorTargets.Set(file.Id, target);

		_messenger.Send(new OpenAtTargetMessage(file));
	}

	/// <inheritdoc />
	public void OpenNote(
		ExplorerItemDtoBase item,
		TextQuery query,
		int offset)
	{
		if (!CanOpen(item))
		{
			return;
		}

		// Stryker disable once String : any text without a match stands for no text
		string note = _noteCipher.Decode(item) ?? string.Empty;

		if (TextQueryFinder.FindNearest(note, query, offset) is not { } start)
		{
			_messenger.Send(new ShowInEditorMessage(item.Id));

			_notification.ShowWarningSnackbar($"{Strings.NoteMatchNotFound}: {QuoteBuilder.Build(item.Name)}");

			return;
		}

		_messenger.Send(new ShowNoteMessage
		{
			ItemId = item.Id,
			Length = query.Text.Length,
			Start = start
		});
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Whether an object is in the tree and its contents are not encrypted.
	/// </summary>
	private bool CanOpen(ExplorerItemDtoBase item)
	{
		if (item.EncryptionStatus != EncryptionStatus.Encrypted && _sessionHierarchy.Hierarchy.FindById(item.Id) is not null)
		{
			return true;
		}

		// The matches of such an object leave the results before the user can choose one, so this is told to the log alone.
		_logger.LogWarning($@"The match in object ""{item.Id}"" is not opened: the object is encrypted or deleted.");

		return false;
	}
	#endregion
}
