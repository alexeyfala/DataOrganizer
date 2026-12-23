using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Helpers;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using Serilog;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.FileContents.Services;

/// <inheritdoc cref="IFilePreviewReader" />
internal sealed class FilePreviewReader : IFilePreviewReader
{
	#region Data
	/// <summary>
	/// Longest start of a text that a preview shows.
	/// </summary>
	private const int MaxPreviewLength = 200;

	/// <inheritdoc cref="IUnlockedFileTextReader" />
	private readonly IUnlockedFileTextReader _fileTextReader;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="FilePreviewReader" /> class.
	/// </summary>
	public FilePreviewReader(
		ILogger logger,
		INotificationService notification,
		IUnlockedFileTextReader fileTextReader)
	{
		_fileTextReader = fileTextReader;

		_logger = logger;

		_notification = notification;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<string?> ReadPreviewAsync(FileDto file)
	{
		FileTextReading reading;

		try
		{
			reading = await _fileTextReader
				.ReadUnlockedAsync(file)
				.ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			// A preview is rendered on demand, so the failure only reaches the log.
			_logger.LogException(ex, breakInDebugger: false);

			return null;
		}

		if (!FileTextStatusRules.HoldsText(
			reading.Status,
			() => _logger.LogError($@"{Strings.FailedToLoadFileContents} of file ""{file.Id}"""),
			// A preview is rendered on demand, so contents that are not text only reach the log.
			() => _logger.LogDebug($@"{Strings.NonTextFileContents} of file ""{file.Id}"""),
			() => _notification.ShowInformationSnackbar(FileContentsMessages.Empty(file.Name))))
		{
			return null;
		}

		_logger.LogDebug($@"Display content prewiew for ""{file.Id}""");

		return reading
			.Text
			.Truncate(MaxPreviewLength);
	}
	#endregion
}
