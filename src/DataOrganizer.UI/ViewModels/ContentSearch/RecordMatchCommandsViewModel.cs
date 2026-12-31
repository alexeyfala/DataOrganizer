using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.Interfaces;
using Serilog;
using System;
using System.Reactive.Subjects;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the commands of the records found in datasets; a hidden value is read when a command needs it.
/// </summary>
internal sealed partial class RecordMatchCommandsViewModel : ObservableDisposableBase, IHiddenValueSource
{
	#region Properties
	/// <summary>
	/// <c>True</c> while an action such as an encryption keeps the hidden values from being read.
	/// </summary>
	public bool IsActionInProgress { private get; set; }

	/// <summary>
	/// <c>True</c> while the panel of the results is shown; no hidden value opens in a closed one.
	/// </summary>
	public bool IsPanelOpen { private get; set; }

	/// <summary>
	/// Rows whose key to highlight where the view shows them.
	/// </summary>
	public IObservable<RecordRowViewModelBase> KeyHighlightSignal => _keyHighlightSignal;

	/// <summary>
	/// Rows whose value to highlight where the view shows them.
	/// </summary>
	public IObservable<RecordRowViewModelBase> ValueHighlightSignal => _valueHighlightSignal;
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Copies the key and the value of a record to the system clipboard.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true)]
	private async Task CopyKeyValueAsync(KeyValueRowViewModel? row)
	{
		if (row is null || !await CopyAsync(row, x => KeyValueText.Compose(row.Key, x)).ConfigureAwait(true))
		{
			return;
		}

		_keyHighlightSignal.OnNext(row);

		_valueHighlightSignal.OnNext(row);
	}

	/// <summary>
	/// Copies the value of a record to the system clipboard.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true)]
	private async Task CopyValueAsync(RecordRowViewModelBase? row)
	{
		if (row is null || !await CopyAsync(row, static x => x).ConfigureAwait(true))
		{
			return;
		}

		_valueHighlightSignal.OnNext(row);
	}

	/// <summary>
	/// Follows the link in a hidden value; the button of an open one follows it by itself.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true)]
	private async Task OpenLinkAsync(RecordRowViewModelBase? row)
	{
		if (row is not { IsHidden: true } || await ReadHiddenValueAsync(row).ConfigureAwait(true) is not { } value)
		{
			return;
		}

		// The system would open anything else too, such as a program.
		if (!value.IsUriFormat())
		{
			_logger.LogWarning("A hidden value is no longer a link and is not opened");

			return;
		}

		try
		{
			_processLauncher.OpenWithShell(new Uri(value).AbsoluteUri);
		}
		catch (Exception ex)
		{
			// The message of the exception holds the link, which is hidden.
			_logger.LogError($"A hidden link did not open: {ex.GetType().Name}", breakInDebugger: false);
		}
	}

	/// <summary>
	/// Shows a hidden value in its row alone and hides a shown one; the dataset keeps its own state.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true)]
	private async Task ToggleValueAsync(RecordRowViewModelBase? row)
	{
		if (row is null)
		{
			return;
		}

		if (!row.IsHidden)
		{
			row.HideValue();

			return;
		}

		string? value = await ReadHiddenValueAsync(row).ConfigureAwait(true);

		// The panel may have closed or the row may have left the list while the value was read.
		if (value is null || !IsPanelOpen || !_results.Contains(row))
		{
			return;
		}

		row.ShowValue(value);
	}
	#endregion

	#region Data
	/// <inheritdoc cref="IClipboardTextWriter" />
	private readonly IClipboardTextWriter _clipboardWriter;

	/// <inheritdoc cref="IHiddenValueReader" />
	private readonly IHiddenValueReader _hiddenValueReader;

	/// <inheritdoc cref="KeyHighlightSignal" />
	private readonly Subject<RecordRowViewModelBase> _keyHighlightSignal = new();

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IProcessLauncher" />
	private readonly IProcessLauncher _processLauncher;

	/// <inheritdoc cref="ContentSearchResultsViewModel" />
	private readonly ContentSearchResultsViewModel _results;

	/// <inheritdoc cref="ValueHighlightSignal" />
	private readonly Subject<RecordRowViewModelBase> _valueHighlightSignal = new();
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="RecordMatchCommandsViewModel" /> class.
	/// </summary>
	public RecordMatchCommandsViewModel(
		ContentSearchResultsViewModel results,
		IClipboardTextWriter clipboardWriter,
		IHiddenValueReader hiddenValueReader,
		ILogger logger,
		INotificationService notification,
		IProcessLauncher processLauncher)
	{
		_clipboardWriter = clipboardWriter;

		_hiddenValueReader = hiddenValueReader;

		_logger = logger;

		_notification = notification;

		_processLauncher = processLauncher;

		_results = results;

		_disposables.Add(_keyHighlightSignal);

		_disposables.Add(_valueHighlightSignal);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<IStoredHiddenValue?> PrepareAsync(object? row)
	{
		return row is RecordRowViewModelBase { IsHidden: true } hiddenRow && CreateRequest(hiddenRow) is { } request
			? await _hiddenValueReader.PrepareAsync(request).ConfigureAwait(true)
			: null;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Copies the text that <paramref name="compose" /> makes of the value of a record; <c>true</c> when the clipboard took
	/// it and the row can still be highlighted.
	/// </summary>
	private async Task<bool> CopyAsync(RecordRowViewModelBase row, Func<string, string> compose)
	{
		// Taken before the reading: contents hidden meanwhile are no longer decrypted, and the copy would lose its markers.
		bool isSensitive = row.Item.EncryptionStatus == EncryptionStatus.Decrypted;

		string? value = row.IsHidden
			? await ReadHiddenValueAsync(row).ConfigureAwait(true)
			: row.Value ?? string.Empty;

		if (value is null)
		{
			return false;
		}

		bool isWritten = await _clipboardWriter
			.WriteTextAsync(compose(value), isSensitive)
			.ConfigureAwait(true);

		// The window may have closed while the text was written.
		return isWritten && !IsDisposed;
	}

	/// <summary>
	/// Describes the hidden value of a record to its reader; <c>null</c> when it cannot be read now, which the user is told.
	/// </summary>
	private HiddenValueRequest? CreateRequest(RecordRowViewModelBase row)
	{
		if (row.Item is not FileDto file)
		{
			return null;
		}

		// The database and the status of the dataset may disagree until the action ends.
		if (IsActionInProgress)
		{
			_notification.ShowWarningSnackbar(Strings.AnotherOperationInProgress);

			return null;
		}

		return new()
		{
			File = file,
			IsChanged = _results.IsChanged(file.Id),
			Key = row.Key,
			Position = row.Position
		};
	}

	/// <summary>
	/// Reads the hidden value of a record; <c>null</c> when it is refused, which the user is told.
	/// </summary>
	private async Task<string?> ReadHiddenValueAsync(RecordRowViewModelBase row)
	{
		return CreateRequest(row) is { } request
			? await _hiddenValueReader.ReadAsync(request).ConfigureAwait(true)
			: null;
	}
	#endregion
}
