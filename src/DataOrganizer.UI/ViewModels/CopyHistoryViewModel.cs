using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.FilteredLists.Extensions;
using DataOrganizer.Hierarchy.FilteredLists.Helpers;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Messages;
using System;
using System.Collections.ObjectModel;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// View model for <c>CopyHistoryView</c>.
/// </summary>
public sealed partial class CopyHistoryViewModel :
	FileListViewModelBase,
	IRecipient<CopyHistoryClearedMessage>,
	IRecipient<CopyHistoryFileAddedMessage>,
	IRecipient<CopyHistoryFileRemovedMessage>
{
	#region Properties
	/// <summary>
	/// Search value within <see cref="Items" />.
	/// </summary>
	[ObservableProperty]
	public partial string? HistorySearch { get; set; }

	/// <summary>
	/// <c>True</c> when <see cref="Items" /> is empty.
	/// </summary>
	public bool IsEmpty => _filter.IsSourceEmpty;

	/// <summary>
	/// The copy-history files that pass the current filter.
	/// </summary>
	public ReadOnlyObservableCollection<FileDto> Items => _filter.Visible;

	/// <inheritdoc cref="ICopyHistory.SelectedItemId" />
	[ObservableProperty]
	public partial FileDto? SelectedItem { get; set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="SelectedItem" /> changes.
	/// </summary>
	partial void OnSelectedItemChanged(
		FileDto? oldValue,
		FileDto? newValue)
	{
		_previousSelectedItem = oldValue;

		// A disposed list lets go of its files, which is not a choice.
		if (IsDisposed)
		{
			return;
		}

		_copyHistory.SelectedItemId = newValue?.Id ?? default;
	}
	#endregion

	#region Data
	/// <inheritdoc cref="ICopyHistory" />
	private readonly ICopyHistory _copyHistory;

	/// <summary>
	/// <inheritdoc cref="FilteredCollection{T}" /> <see cref="Items" />.
	/// </summary>
	private readonly FilteredCollection<FileDto> _filter;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <summary>
	/// Previous <see cref="SelectedItem" /> value.
	/// </summary>
	private FileDto? _previousSelectedItem;
	#endregion

	#region Constructors
	/// <summary>
	/// Fills the list with the files of the copy history, selects the file chosen last and registers for messages.
	/// </summary>
	public CopyHistoryViewModel(
		IContentCopier contentCopier,
		ICopyHistory copyHistory,
		IDispatcherAccessor dispatcher,
		IMessenger messenger,
		ISessionHierarchy sessionHierarchy,
		ITaskExceptionHandler exceptionHandler,
		TimeProvider timeProvider) : base(
			contentCopier,
			messenger,
			exceptionHandler)
	{
		_copyHistory = copyHistory;

		_messenger = messenger;

		_filter = new(
			dispatcher,
			this.FilterPredicate(
				x => x.HistorySearch,
				timeProvider),
			autoRefreshOn: x => x.Name);

		_filter.AddRange(sessionHierarchy.Hierarchy.FilterFilesById(copyHistory.ItemIds));

		Guid selectedId = copyHistory.SelectedItemId;

		_filter.PostToUi(() => SelectedItem = _filter.FirstOrDefaultFromSource(x => x.Id == selectedId));

		messenger.RegisterAll(this);

		// The item chosen last comes back when the search shows it again while nothing is chosen.
		_filter
			.WhenShown(() => _previousSelectedItem)
			.Where(_ => SelectedItem is null)
			.Subscribe(x => SelectedItem = x)
			.DisposeWith(_disposables);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Empties the list, its search and its choice.
	/// </summary>
	public void Receive(CopyHistoryClearedMessage message)
	{
		HistorySearch = null;

		SelectedItem = null;

		_filter.Clear();
	}

	/// <summary>
	/// Inserts the copied file at the top of the list or moves it there.
	/// </summary>
	public void Receive(CopyHistoryFileAddedMessage message)
	{
		if (_filter.Contains(message.File))
		{
			_filter.Reorder(message.File, 0);
		}
		else
		{
			_filter.InsertAndRebuild(message.File, 0);
		}
	}

	/// <summary>
	/// Removes the file from the list.
	/// </summary>
	public void Receive(CopyHistoryFileRemovedMessage message) => _filter.Remove(message.File);

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		base.AfterDispose();

		_messenger.UnregisterAll(this);

		_filter.Dispose();

		SelectedItem = null;
	}

	/// <inheritdoc />
	protected override void SelectFile(FileDto file) => SelectedItem = file;
	#endregion
}
