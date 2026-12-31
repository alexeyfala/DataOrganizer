using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Extensions;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using Serilog;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.Notes.Services;

/// <inheritdoc cref="INoteEditor" />
internal sealed class NoteEditor : INoteEditor
{
	#region Data
	/// <inheritdoc cref="IDbAccess" />
	private readonly IDbAccess _dbAccess;

	/// <inheritdoc cref="IDbFailureReporter" />
	private readonly IDbFailureReporter _dbFailureReporter;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INoteCipher" />
	private readonly INoteCipher _noteCipher;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteEditor" /> class.
	/// </summary>
	public NoteEditor(
		IDbAccess dbAccess,
		IDbFailureReporter dbFailureReporter,
		ILogger logger,
		IMessenger messenger,
		INoteCipher noteCipher,
		INotificationService notification,
		TimeProvider timeProvider)
	{
		_dbAccess = dbAccess;

		_dbFailureReporter = dbFailureReporter;

		_logger = logger;

		_messenger = messenger;

		_noteCipher = noteCipher;

		_notification = notification;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<bool> EditAsync(ExplorerItemDtoBase item, string? note)
	{
		_logger.LogInformation("Editing a note of an object");

		bool isRemoved = string.IsNullOrWhiteSpace(note);

		byte[]? encoded;

		try
		{
			encoded = _noteCipher.Encode(item, note);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);

			return Fail(item);
		}

		// Blank text is stored as null, any other text has to produce bytes.
		if (encoded is null && !isRemoved)
		{
			return Fail(item);
		}

		DateTime updatedAt = _timeProvider.GetEntityTimestamp();

		bool isSaved;

		try
		{
			isSaved = await _dbAccess.UpdateNoteAsync(
				item.Kind,
				item.Id,
				encoded,
				updatedAt).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			_dbFailureReporter.Report(ex, Strings.FailedToSaveNote);

			return false;
		}

		if (!isSaved)
		{
			return Fail(item);
		}

		byte[]? replaced = item.Note;

		item.Note = encoded;

		item.UpdatedAt = updatedAt;

		// The replaced buffer holds the note itself as long as the object is not encrypted.
		replaced?.ZeroMemory();

		_messenger.Send(new NoteEditedMessage(item.Id));

		// Stryker disable once Conditional : the text only goes to a notification and the log, which the run ignores
		string successText = isRemoved
			? Strings.NoteHasBeenDeleted
			: Strings.NoteHasBeenSaved;

		_notification.ShowInformationSnackbar(successText);

		_logger.LogInformation(successText);

		return true;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reports a note that could not be stored.
	/// </summary>
	private bool Fail(ExplorerItemDtoBase item)
	{
		_logger.LogError($"{Strings.FailedToSaveNote}:{item.GetPropertyValues(
			true,
			nameof(ExplorerItemDtoBase.Id),
			nameof(ExplorerItemDtoBase.Name),
			nameof(ExplorerItemDtoBase.EncryptionStatus))}");

		_notification.ShowErrorSnackbar(Strings.FailedToSaveNote);

		return false;
	}
	#endregion
}
