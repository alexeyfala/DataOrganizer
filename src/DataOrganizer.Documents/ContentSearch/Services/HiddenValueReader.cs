using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <inheritdoc cref="IHiddenValueReader" />
internal sealed class HiddenValueReader : IHiddenValueReader
{
	#region Data
	/// <inheritdoc cref="IFileContentsOpener" />
	private readonly IFileContentsOpener _fileContentsOpener;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IUnlockedContentsOpener" />
	private readonly IUnlockedContentsOpener _unlockedContentsOpener;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="HiddenValueReader" /> class.
	/// </summary>
	public HiddenValueReader(
		IFileContentsOpener fileContentsOpener,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		INotificationService notification,
		IUnlockedContentsOpener unlockedContentsOpener)
	{
		_fileContentsOpener = fileContentsOpener;

		_jsonSerializer = jsonSerializer;

		_logger = logger;

		_notification = notification;

		_unlockedContentsOpener = unlockedContentsOpener;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<IStoredHiddenValue?> PrepareAsync(HiddenValueRequest request)
	{
		FileDto file = request.File;

		// The rows of such a dataset are about to leave the results, so this is told to the log alone.
		if (file.EncryptionStatus == EncryptionStatus.Encrypted)
		{
			_logger.LogWarning($@"A hidden value of dataset ""{file.Id}"" is not read: the dataset is encrypted.");

			return null;
		}

		if (request.IsChanged)
		{
			_notification.ShowWarningSnackbar(ContentSearchMessages.DatasetChanged(file.Name));

			return null;
		}

		// No keeper is given, so the contents come as they are stored.
		if (await _fileContentsOpener
			.OpenAsync(file.Id, keeperId: null, file.Name, file.Kind)
			.ConfigureAwait(true) is not { } contents)
		{
			return null;
		}

		return new StoredHiddenValue(
			contents,
			request,
			_jsonSerializer,
			_logger,
			_notification,
			_unlockedContentsOpener);
	}

	/// <inheritdoc />
	public async Task<string?> ReadAsync(HiddenValueRequest request)
	{
		using IStoredHiddenValue? value = await PrepareAsync(request).ConfigureAwait(true);

		return value?.Open();
	}
	#endregion
}
