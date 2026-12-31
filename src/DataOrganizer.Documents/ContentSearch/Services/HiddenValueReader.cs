using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.FileContents.Helpers;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using Serilog;
using System;
using System.Linq;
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
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="HiddenValueReader" /> class.
	/// </summary>
	public HiddenValueReader(
		IFileContentsOpener fileContentsOpener,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		INotificationService notification)
	{
		_fileContentsOpener = fileContentsOpener;

		_jsonSerializer = jsonSerializer;

		_logger = logger;

		_notification = notification;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<string?> ReadAsync(HiddenValueRequest request)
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
			TellChanged(file);

			return null;
		}

		if (await _fileContentsOpener
			.OpenAsync(file.Id, file.FindUnlockedKeeper()?.Id, file.Name, file.Kind)
			.ConfigureAwait(true) is not { } contents)
		{
			return null;
		}

		try
		{
			if (FindValue(contents, request) is { Length: > 0 } value)
			{
				return value;
			}

			TellChanged(file);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			_notification.ShowErrorSnackbar(FileContentsMessages.FailedToLoad(file.Name));
		}

		return null;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Takes the value out of the contents of the dataset and wipes them; <c>null</c> when its place holds a record of another
	/// kind or with another key.
	/// </summary>
	private string? FindValue(byte[] contents, HiddenValueRequest request)
	{
		try
		{
			DatasetRecordBase? record = DatasetRecordTree
				.FlattenInOrder(DatasetContents.Read(_jsonSerializer, contents))
				.ElementAtOrDefault(request.Position);

			return record is ValueRecordBase found && string.Equals(DatasetRecordNames.GetKey(found), request.Key, StringComparison.Ordinal)
				? found.Value
				: null;
		}
		finally
		{
			contents.ZeroMemory();
		}
	}

	/// <summary>
	/// Tells the user that the place of the value may hold another one.
	/// </summary>
	private void TellChanged(FileDto file)
	{
		_notification.ShowWarningSnackbar($"{Strings.DatasetChangedAfterSearch}: {QuoteBuilder.Build(file.Name)}");
	}
	#endregion
}
