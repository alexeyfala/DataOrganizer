using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Extensions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DynamicData;
using DynamicData.Binding;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the results of the content search: the rows of the objects found, which leave the list once their
/// contents are hidden or the object is deleted, and the numbers of the search.
/// </summary>
internal sealed partial class ContentSearchResultsViewModel : ObservableDisposableBase
{
	#region Properties
	/// <summary>
	/// <c>True</c> while there is a search, a running one too, whose results can be handled.
	/// </summary>
	public bool HasSearch => Totals is not null;

	/// <summary>
	/// Query of the last search; <c>null</c> without one.
	/// </summary>
	public TextQuery? Query { get; private set; }

	/// <summary>
	/// Rows of the list: each object found, then its matches unless it is collapsed.
	/// </summary>
	public ContentSearchRowCollection Rows { get; } = [];

	/// <summary>
	/// Numbers of the last search; <c>null</c> without one.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CollapseAllCommand))]
	[NotifyCanExecuteChangedFor(nameof(ExpandAllCommand))]
	[NotifyPropertyChangedFor(nameof(HasSearch))]
	public partial ContentSearchTotals? Totals { get; private set; }
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Leaves only the rows of the objects in the list, of those still to be found too.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasSearch))]
	private void CollapseAll()
	{
		_isCollapsed = true;

		foreach (FoundObjectRowViewModel foundObject in _foundObjects.Items)
		{
			foundObject.IsExpanded = false;
		}

		Rows.RemoveAll(static x => x is not FoundObjectRowViewModel);
	}

	/// <summary>
	/// Shows the matches of every object, of those still to be found too.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasSearch))]
	private void ExpandAll()
	{
		_isCollapsed = false;

		// From the end up, so that the rows above keep their places.
		for (int index = Rows.Count - 1; index >= 0; index--)
		{
			if (Rows[index] is FoundObjectRowViewModel { IsExpanded: false } foundObject)
			{
				Expand(foundObject, index);
			}
		}
	}

	/// <summary>
	/// Takes the matches of an object off the list or puts them back.
	/// </summary>
	[RelayCommand]
	private void ToggleExpanded(FoundObjectRowViewModel foundObject)
	{
		if (!foundObject.IsExpanded)
		{
			Expand(foundObject, Rows.IndexOf(foundObject));

			return;
		}

		foundObject.IsExpanded = false;

		Rows.RemoveAll(x => x.Item == foundObject.Item && x != foundObject);
	}
	#endregion

	#region Data
	/// <summary>
	/// Identifiers of the objects edited since the search began.
	/// </summary>
	private readonly HashSet<Guid> _changedIds = [];

	/// <summary>
	/// Identifiers of the objects whose notes were edited since the search began; the records of a dataset keep their
	/// places, so its hidden values still open.
	/// </summary>
	private readonly HashSet<Guid> _changedNoteIds = [];

	/// <summary>
	/// Identifiers of the objects deleted since the search began, whose results may still come.
	/// </summary>
	private readonly HashSet<Guid> _deletedIds = [];

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <summary>
	/// Rows of the objects found, by the identifier of the object.
	/// </summary>
	private readonly SourceCache<FoundObjectRowViewModel, Guid> _foundObjects = new(static x => x.Item.Id);

	/// <summary>
	/// Identifiers of the objects whose rows are about to leave the list.
	/// </summary>
	private readonly HashSet<Guid> _leavingIds = [];

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <summary>
	/// Identifiers of the objects whose contents could not be read.
	/// </summary>
	private readonly HashSet<Guid> _unreadableIds = [];

	/// <summary>
	/// Number of objects that stay encrypted.
	/// </summary>
	private int _closedCount;

	/// <summary>
	/// <c>True</c> while an object found comes to the list without its matches.
	/// </summary>
	private bool _isCollapsed;

	/// <summary>
	/// Number of objects whose contents were searched.
	/// </summary>
	private int _searchedCount;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the encryption status and the name of the objects found.
	/// </summary>
	public ContentSearchResultsViewModel(IDispatcherAccessor dispatcher, IMessenger messenger)
	{
		_dispatcher = dispatcher;

		_messenger = messenger;

		// Contents get hidden in several ways, and each of them ends in this status.
		_foundObjects
			.Connect()
			.MergeMany(static x => x.Item.WhenPropertyChanged(static y => y.EncryptionStatus, notifyOnInitialValue: false))
			.Where(static x => x.Value == EncryptionStatus.Encrypted)
			.Subscribe(x => RemoveSoon(x.Sender.Id))
			.DisposeWith(_disposables);

		_foundObjects
			.Connect()
			.MergeMany(static x => x.Item
				.WhenPropertyChanged(static y => y.Name, notifyOnInitialValue: false)
				.Select(_ => x))
			.Subscribe(static x => x.NotifyNameChanged())
			.DisposeWith(_disposables);

		_disposables.Add(_foundObjects);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Adds a portion of the results; an object deleted or hidden since the search looked at it gets no rows.
	/// </summary>
	public void Add(ContentSearchReport report)
	{
		if (Query is not { } query)
		{
			return;
		}

		List<FoundObjectRowViewModel> foundObjects = [];

		List<ContentSearchRowViewModelBase> rows = [];

		foreach (ObjectSearchResult result in report.Results)
		{
			bool isDeleted = _deletedIds.Contains(result.Item.Id);

			Count(result, isDeleted);

			if (result.Matches.Count == 0
				|| isDeleted
				|| result.Item.EncryptionStatus == EncryptionStatus.Encrypted)
			{
				continue;
			}

			FoundObjectRowViewModel foundObject = new(result, query)
			{
				// Not for a text: its last edits are saved as the search begins, before it reads them.
				IsChangedAfterSearch = (result.Item.Kind == EntityKind.Dataset && IsChanged(result.Item.Id))
					|| _changedNoteIds.Contains(result.Item.Id),
				IsExpanded = !_isCollapsed
			};

			// The editor may show as hidden what the search has read as open: in the read-only mode nothing is saved.
			if (foundObject.Item.Kind == EntityKind.Dataset && _messenger.RequestDatasetRecords(foundObject.Item.Id) is { } records)
			{
				HideValues(foundObject, records);
			}

			foundObjects.Add(foundObject);

			rows.Add(foundObject);

			if (foundObject.IsExpanded)
			{
				rows.AddRange(foundObject.MatchRows);
			}
		}

		_foundObjects.AddOrUpdate(foundObjects);

		Rows.AddRange(rows);

		UpdateTotals(report.State);
	}

	/// <summary>
	/// Empties the list for a new search of <paramref name="query" />.
	/// </summary>
	public void Begin(TextQuery query)
	{
		Clear();

		Query = query;

		UpdateTotals(ContentSearchState.Running);
	}

	/// <summary>
	/// Marks the search as stopped and keeps what it has found.
	/// </summary>
	public void Cancel() => UpdateTotals(ContentSearchState.Cancelled);

	/// <summary>
	/// Forgets the search and its results.
	/// </summary>
	public void Clear()
	{
		Rows.RemoveAll(static _ => true);

		_foundObjects.Clear();

		_changedIds.Clear();

		_changedNoteIds.Clear();

		_deletedIds.Clear();

		_unreadableIds.Clear();

		_closedCount = 0;

		_isCollapsed = false;

		_searchedCount = 0;

		Query = null;

		Totals = null;
	}

	/// <summary>
	/// Whether a row is among the results, shown or collapsed.
	/// </summary>
	public bool Contains(ContentSearchRowViewModelBase row)
	{
		return !_leavingIds.Contains(row.Item.Id)
			&& _foundObjects.Lookup(row.Item.Id) is { HasValue: true } foundObject
			&& foundObject.Value.MatchRows.Contains(row);
	}

	/// <summary>
	/// Hides the values that the user has opened in the results.
	/// </summary>
	public void HideOpenedValues()
	{
		foreach (RecordRowViewModelBase row in _foundObjects
			.Items
			.SelectMany(static x => x.MatchRows)
			.OfType<RecordRowViewModelBase>()
			.Where(static x => x.IsSecret))
		{
			row.HideValue();
		}
	}

	/// <summary>
	/// Hides the found values of a dataset that its editor, which shows <paramref name="records" />, shows no longer.
	/// </summary>
	public void HideValues(Guid id, IReadOnlyList<DatasetRecordBase> records)
	{
		if (_foundObjects.Lookup(id) is not { HasValue: true } foundObject)
		{
			return;
		}

		HideValues(foundObject.Value, records);
	}

	/// <summary>
	/// Whether an object was edited since the search began.
	/// </summary>
	public bool IsChanged(Guid id) => _changedIds.Contains(id);

	/// <summary>
	/// Marks an object as edited after the search, in the list or still to come to it.
	/// </summary>
	public void MarkChanged(Guid id)
	{
		_ = _changedIds.Add(id);

		MarkRow(id);
	}

	/// <summary>
	/// Marks an object whose note was edited after the search, in the list or still to come to it.
	/// </summary>
	public void MarkNoteChanged(Guid id)
	{
		_ = _changedNoteIds.Add(id);

		MarkRow(id);
	}

	/// <summary>
	/// Takes the rows of deleted objects off the list.
	/// </summary>
	public void RemoveDeleted(IReadOnlySet<Guid> ids)
	{
		if (Totals is not { } totals)
		{
			return;
		}

		_deletedIds.UnionWith(ids);

		// A file deleted before the search came to it reads as a damaged one.
		_unreadableIds.ExceptWith(ids);

		UpdateTotals(totals.State);

		foreach (Guid id in ids.Where(x => _foundObjects.Lookup(x).HasValue))
		{
			RemoveSoon(id);
		}
	}
	#endregion

	#region Helpers
	/// <inheritdoc cref="HideValues(Guid, IReadOnlyList{DatasetRecordBase})" />
	private static void HideValues(FoundObjectRowViewModel foundObject, IReadOnlyList<DatasetRecordBase> records)
	{
		OpenDatasetValues shownValues = new(records);

		foreach (RecordRowViewModelBase row in foundObject.MatchRows.OfType<RecordRowViewModelBase>())
		{
			if (row.Value is { Length: > 0 } value && !shownValues.Shows(row.Position, row.Key, value))
			{
				row.HideValue();
			}
		}
	}

	/// <summary>
	/// Counts the result of an object by its status.
	/// </summary>
	private void Count(ObjectSearchResult result, bool isDeleted)
	{
		switch (result.Status)
		{
			case ObjectSearchStatus.Closed:
				_closedCount++;
				break;
			case ObjectSearchStatus.Searched:
				_searchedCount++;
				break;
			case ObjectSearchStatus.Unreadable when !isDeleted:
				_ = _unreadableIds.Add(result.Item.Id);
				break;
		}
	}

	/// <summary>
	/// Puts the matches of an object below its row at <paramref name="index" />.
	/// </summary>
	private void Expand(FoundObjectRowViewModel foundObject, int index)
	{
		foundObject.IsExpanded = true;

		Rows.InsertRange(index + 1, foundObject.MatchRows);
	}

	/// <summary>
	/// Marks the row of an object as changed after the search when the object is in the list.
	/// </summary>
	private void MarkRow(Guid id)
	{
		if (_foundObjects.Lookup(id) is not { HasValue: true } foundObject)
		{
			return;
		}

		foundObject.Value.IsChangedAfterSearch = true;
	}

	/// <summary>
	/// Takes the rows of the objects in <see cref="_leavingIds" /> off the list.
	/// </summary>
	private void RemoveLeaving()
	{
		if (IsDisposed)
		{
			return;
		}

		Rows.RemoveAll(x => _leavingIds.Contains(x.Item.Id));

		_foundObjects.RemoveKeys(_leavingIds);

		_leavingIds.Clear();

		if (Totals is not { } totals)
		{
			return;
		}

		UpdateTotals(totals.State);
	}

	/// <summary>
	/// Takes the rows of an object off the list together with those of the other objects that leave at the same moment: the
	/// contents of thousands of files get hidden one by one.
	/// </summary>
	private void RemoveSoon(Guid id)
	{
		if (!_leavingIds.Add(id) || _leavingIds.Count > 1)
		{
			return;
		}

		_dispatcher.Post(RemoveLeaving);
	}

	/// <summary>
	/// Counts the results again for a search in <paramref name="state" />.
	/// </summary>
	private void UpdateTotals(ContentSearchState state)
	{
		Totals = new()
		{
			Closed = _closedCount,
			Matches = _foundObjects.Items.Sum(static x => x.MatchCount),
			MatchingObjects = _foundObjects.Count,
			Searched = _searchedCount,
			State = state,
			Unreadable = _unreadableIds.Count
		};
	}
	#endregion
}
