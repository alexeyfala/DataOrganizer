using DataOrganizer.Database.Entities.Extensions;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Exceptions;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Security.Dto;
using DataOrganizer.Security.Enums;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Interfaces;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Security.Services;

/// <inheritdoc cref="IEncryptedContentWriter" />
public sealed class EncryptedContentWriter : IEncryptedContentWriter
{
	#region Data
	/// <inheritdoc cref="IDbAccess" />
	private readonly IDbAccess _dbAccess;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="EncryptedContentWriter" /> class.
	/// </summary>
	public EncryptedContentWriter(
		IDbAccess dbAccess,
		IDispatcherAccessor dispatcher,
		ILogger logger,
		INotificationService notification,
		TimeProvider timeProvider)
	{
		_dbAccess = dbAccess;

		_dispatcher = dispatcher;

		_logger = logger;

		_notification = notification;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<UpdateDatabaseOutcome> UpdateDatabaseAsync(
		UpdateDatabaseParameters parameters,
		CancellationToken token = default)
	{
		try
		{
			ProtectionUpdate update = new()
			{
				Contents = parameters.Contents.ToDictionary(x => x.Id, x => x.Contents),
				EncryptedDek = parameters.EncryptedDek,
				FileNotes = parameters
					.Notes
					.Where(x => !x.IsFolderNote())
					.ToDictionary(x => x.Id, x => x.Note),
				FolderId = parameters.Folder.Id,
				FolderNotes = parameters
					.Notes
					.Where(x => x.IsFolderNote())
					.ToDictionary(x => x.Id, x => x.Note),
				UpdatedAt = _timeProvider.GetEntityTimestamp()
			};

			await _dbAccess
				.UpdateProtectionAsync(update, token)
				.ConfigureAwait(false);

			await _dispatcher
				.PostAsync(() => ApplyChanges(parameters, update))
				.ConfigureAwait(false);

			return UpdateDatabaseOutcome.Saved;
		}
		catch (DatabaseNotWritableException ex)
		{
			// The database turned the transaction down, which is a refusal and not a bug.
			_logger.LogException(ex, breakInDebugger: false);

			return Fail(UpdateDatabaseOutcome.SaveFailed);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);

			return Fail(UpdateDatabaseOutcome.ExceptionThrown);
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gives the folder, its subfolders and the files their new status, notes, dates and wrapped key, as
	/// <paramref name="update" /> wrote them to the database.
	/// </summary>
	private static void ApplyChanges(UpdateDatabaseParameters parameters, ProtectionUpdate update)
	{
		ExplorerItemDtoBase[] objects =
		[
			.. parameters.Folder.WithSubfolders(),
			.. parameters.Files
		];

		objects.ForEach(x => x.EncryptionStatus = parameters.NewStatus);

		ApplyNotes(objects, parameters.Notes);

		ApplyDates(objects, update);

		parameters
			.Folder
			.EncryptedDek = parameters.EncryptedDek;
	}

	/// <summary>
	/// Dates the objects whose rows the update dates: the files with new contents and the folders with new notes.
	/// </summary>
	private static void ApplyDates(ExplorerItemDtoBase[] objects, ProtectionUpdate update)
	{
		objects
			.Where(x => update.Contents.ContainsKey(x.Id) || update.FolderNotes.ContainsKey(x.Id))
			.ForEach(x => x.UpdatedAt = update.UpdatedAt);
	}

	/// <summary>
	/// Applies the processed notes to the objects, wiping the replaced buffers.
	/// </summary>
	private static void ApplyNotes(ExplorerItemDtoBase[] objects, NoteUpdate[] notes)
	{
		// Stryker disable once Block,Statement : without notes the loop below finds nothing to apply
		if (notes.Length == 0)
		{
			return;
		}

		Dictionary<Guid, byte[]> processed = notes.ToDictionary(x => x.Id, x => x.Note);

		foreach (ExplorerItemDtoBase item in objects)
		{
			if (!processed.TryGetValue(item.Id, out byte[]? note))
			{
				continue;
			}

			byte[]? replaced = item.Note;

			item.Note = note;

			// The replaced buffer holds the note in plain text after an encryption.
			replaced?.ZeroMemory();
		}
	}

	/// <summary>
	/// Tells that the contents were not written and gives <paramref name="outcome" /> back.
	/// </summary>
	private UpdateDatabaseOutcome Fail(UpdateDatabaseOutcome outcome)
	{
		_notification.ShowErrorSnackbar(Strings.FailedToProcessContents);

		return outcome;
	}
	#endregion
}
