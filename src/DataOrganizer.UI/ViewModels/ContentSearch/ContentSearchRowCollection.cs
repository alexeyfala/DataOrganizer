using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Rows of the results of the content search, which come and go in ranges with one event for each: the list numbers all
/// its rows anew at every event.
/// </summary>
internal sealed class ContentSearchRowCollection : ObservableCollection<ContentSearchRowViewModelBase>
{
	#region Methods
	/// <summary>
	/// Adds the rows to the end.
	/// </summary>
	public void AddRange(IReadOnlyList<ContentSearchRowViewModelBase> rows) => InsertRange(Count, rows);

	/// <summary>
	/// Puts the rows before the one at <paramref name="index" />.
	/// </summary>
	public void InsertRange(int index, IReadOnlyList<ContentSearchRowViewModelBase> rows)
	{
		if (rows.Count == 0)
		{
			return;
		}

		CheckReentrancy();

		((List<ContentSearchRowViewModelBase>)Items).InsertRange(index, rows);

		NotifyChanged(NotifyCollectionChangedAction.Add, [.. rows], index);
	}

	/// <summary>
	/// Removes the rows that satisfy <paramref name="condition" />, neighbours together. The event is a removal even when no
	/// row stays: a reset would leave the views of the rows in the tree, hidden with their text.
	/// </summary>
	public void RemoveAll(Predicate<ContentSearchRowViewModelBase> condition)
	{
		CheckReentrancy();

		int end = Count;

		for (int index = Count - 1; index >= 0; index--)
		{
			if (condition(this[index]))
			{
				continue;
			}

			RemoveBetween(index + 1, end);

			end = index;
		}

		RemoveBetween(0, end);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Raises the events of a change of a range of rows.
	/// </summary>
	private void NotifyChanged(
		NotifyCollectionChangedAction action,
		ContentSearchRowViewModelBase[] rows,
		int index)
	{
		OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));

		OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));

		OnCollectionChanged(new NotifyCollectionChangedEventArgs(action, (IList)rows, index));
	}

	/// <summary>
	/// Removes the rows from <paramref name="start" /> up to <paramref name="end" />, which stays.
	/// </summary>
	private void RemoveBetween(int start, int end)
	{
		if (start == end)
		{
			return;
		}

		ContentSearchRowViewModelBase[] removed = [.. Items.Take(start..end)];

		((List<ContentSearchRowViewModelBase>)Items).RemoveRange(start, removed.Length);

		NotifyChanged(NotifyCollectionChangedAction.Remove, removed, start);
	}
	#endregion
}
