using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reactive.Subjects;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the commands of the records found in datasets.
/// </summary>
internal sealed partial class RecordMatchCommandsViewModel : ObservableDisposableBase
{
	#region Properties
	/// <summary>
	/// Rows to highlight where the view shows them.
	/// </summary>
	public IObservable<KeyValueRowViewModel> HighlightSignal => _highlightSignal;
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Copies the key and the value of a record to the system clipboard.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanCopyKeyValue))]
	private async Task CopyKeyValueAsync(KeyValueRowViewModel? row)
	{
		// The value may have been hidden after the menu of the row had opened.
		if (!CanCopyKeyValue(row))
		{
			return;
		}

		if (!await _clipboardWriter
			.WriteTextAsync(KeyValueText.Compose(row.Key, row.Value), isSensitive: row.Item.EncryptionStatus == EncryptionStatus.Decrypted)
			.ConfigureAwait(true))
		{
			return;
		}

		// The window may have closed while the text was written.
		if (IsDisposed)
		{
			return;
		}

		_highlightSignal.OnNext(row);
	}
	#endregion

	#region Data
	/// <inheritdoc cref="IClipboardTextWriter" />
	private readonly IClipboardTextWriter _clipboardWriter;

	/// <inheritdoc cref="HighlightSignal" />
	private readonly Subject<KeyValueRowViewModel> _highlightSignal = new();
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="RecordMatchCommandsViewModel" /> class.
	/// </summary>
	public RecordMatchCommandsViewModel(IClipboardTextWriter clipboardWriter)
	{
		_clipboardWriter = clipboardWriter;

		_disposables.Add(_highlightSignal);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="CopyKeyValueCommand" />: a row of a hidden value does not hold the value.
	/// </summary>
	private static bool CanCopyKeyValue([NotNullWhen(true)] KeyValueRowViewModel? row) => row is { IsHidden: false };
	#endregion
}
