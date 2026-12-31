using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.FileContents.Helpers;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using Serilog;
using System;
using System.Linq;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <inheritdoc cref="IStoredHiddenValue" />
internal sealed class StoredHiddenValue : IStoredHiddenValue
{
	#region Data
	/// <summary>
	/// Contents of the dataset as they are stored.
	/// </summary>
	private readonly byte[] _contents;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="HiddenValueRequest" />
	private readonly HiddenValueRequest _request;

	/// <inheritdoc cref="IUnlockedContentsOpener" />
	private readonly IUnlockedContentsOpener _unlockedContentsOpener;

	/// <summary>
	/// <c>True</c> once the contents are of no more use: the value is open, refused or forgotten.
	/// </summary>
	private bool _isSettled;

	/// <summary>
	/// Opened value.
	/// </summary>
	private string? _value;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="StoredHiddenValue" /> class.
	/// </summary>
	public StoredHiddenValue(
		byte[] contents,
		HiddenValueRequest request,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		INotificationService notification,
		IUnlockedContentsOpener unlockedContentsOpener)
	{
		_contents = contents;

		_jsonSerializer = jsonSerializer;

		_logger = logger;

		_notification = notification;

		_request = request;

		_unlockedContentsOpener = unlockedContentsOpener;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		_contents.ZeroMemory();

		_isSettled = true;

		_value = null;
	}

	/// <inheritdoc />
	public string? Open()
	{
		if (_request.File.EncryptionStatus == EncryptionStatus.Encrypted)
		{
			// Another program may ask on every move of the pointer, and one line of the log is enough.
			if (!_isSettled || _value is not null)
			{
				_logger.LogWarning($@"A hidden value of dataset ""{_request.File.Id}"" is not given out: its contents are hidden.");

				Dispose();
			}

			return null;
		}

		if (!_isSettled)
		{
			_isSettled = true;

			_value = ReadValue();
		}

		return _value;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Takes the value out of the opened contents of the dataset and wipes them; <c>null</c> when its place holds a record of
	/// another kind or with another key.
	/// </summary>
	private string? FindValue(byte[] contents)
	{
		try
		{
			DatasetRecordBase? record = DatasetRecordTree
				.FlattenInOrder(DatasetContents.Read(_jsonSerializer, contents))
				.ElementAtOrDefault(_request.Position);

			return record is ValueRecordBase found && string.Equals(DatasetRecordNames.GetKey(found), _request.Key, StringComparison.Ordinal)
				? found.Value
				: null;
		}
		finally
		{
			contents.ZeroMemory();
		}
	}

	/// <summary>
	/// Opens the contents and reads the value; <c>null</c> when it is refused, which the user is told.
	/// </summary>
	private string? ReadValue()
	{
		try
		{
			// The opener itself tells the log why the contents stay closed.
			if (_unlockedContentsOpener.OpenUnlocked(_request.File, _contents) is not { } contents)
			{
				_notification.ShowErrorSnackbar(Strings.FailedToProcessContents);

				return null;
			}

			if (FindValue(contents) is { Length: > 0 } value)
			{
				return value;
			}

			_notification.ShowWarningSnackbar(ContentSearchMessages.DatasetChanged(_request.File.Name));
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			_notification.ShowErrorSnackbar(FileContentsMessages.FailedToLoad(_request.File.Name));
		}

		return null;
	}
	#endregion
}
