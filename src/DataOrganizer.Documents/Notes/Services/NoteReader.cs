using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using Serilog;
using System;

namespace DataOrganizer.Documents.Notes.Services;

/// <inheritdoc cref="INoteReader" />
internal sealed class NoteReader : INoteReader
{
	#region Data
	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INoteCipher" />
	private readonly INoteCipher _noteCipher;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteReader" /> class.
	/// </summary>
	public NoteReader(
		ILogger logger,
		INoteCipher noteCipher,
		INotificationService notification)
	{
		_logger = logger;

		_noteCipher = noteCipher;

		_notification = notification;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public string? ReadNote(ExplorerItemDtoBase? item)
	{
		// An encrypted note is not a failure: the object is shown with a tooltip instead of the popup.
		if (item is not { } dto
			|| dto.Note is not { } note
			|| note.IsEmpty()
			|| dto.EncryptionStatus == EncryptionStatus.Encrypted)
		{
			return null;
		}

		try
		{
			if (_noteCipher.Decode(dto) is { } text)
			{
				return text;
			}

			_logger.LogError($"{Strings.FailedToReadNote}:{dto.GetPropertyValues(
				true,
				nameof(ExplorerItemDtoBase.Id),
				nameof(ExplorerItemDtoBase.Name),
				nameof(ExplorerItemDtoBase.EncryptionStatus))}");
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}

		_notification.ShowErrorSnackbar(Strings.FailedToReadNote);

		return null;
	}
	#endregion
}
