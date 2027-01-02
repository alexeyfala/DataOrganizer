using Avalonia.Controls;
using DataOrganizer.UI.Dto;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Containers built for the items of a list, with the index and the item of each. Items are told apart by reference, so
/// each must be an object of its own.
/// </summary>
internal sealed class RealizedItems
{
	#region Properties
	/// <summary>
	/// Containers built for items.
	/// </summary>
	public IReadOnlyCollection<Control> Containers => _items.Keys;
	#endregion

	#region Data
	/// <summary>
	/// Item of each container.
	/// </summary>
	private readonly Dictionary<Control, RealizedItem> _items = [];
	#endregion

	#region Methods
	/// <summary>
	/// Keeps a container built for the item at <paramref name="index" />.
	/// </summary>
	public void Add(
		Control container,
		int index,
		object? item) => _items.Add(container, new RealizedItem(index, item));

	/// <summary>
	/// Container of the item at <paramref name="index" />; <c>null</c> when none is built for it.
	/// </summary>
	public Control? GetContainer(int index) => _items.FirstOrDefault(x => x.Value.Index == index).Key;

	/// <summary>
	/// Index of the item of <paramref name="container" />; -1 for a container that is not built for an item.
	/// </summary>
	public int GetIndex(Control container) => _items.TryGetValue(container, out RealizedItem item) ? item.Index : -1;

	/// <summary>
	/// Whether the change <paramref name="e" />, not applied yet, removes the item of <paramref name="container" />.
	/// </summary>
	public bool IsRemoved(Control container, NotifyCollectionChangedEventArgs e)
	{
		return e.Action == NotifyCollectionChangedAction.Remove
			&& GetIndex(container) is >= 0 and int index
			&& GetIndexAfterRemoval(
				index,
				e.OldStartingIndex,
				e.OldItems!.Count) < 0;
	}

	/// <summary>
	/// Forgets a container.
	/// </summary>
	public void Remove(Control container) => _items.Remove(container);

	/// <summary>
	/// Gives each container the index its item has in <paramref name="items" /> after the change <paramref name="e" />,
	/// telling <paramref name="indexChanged" /> the old and the new index, and forgets the containers whose items are gone.
	/// </summary>
	/// <returns>The containers forgotten.</returns>
	public IReadOnlyList<Control> Renumber(
		IReadOnlyList<object?> items,
		NotifyCollectionChangedEventArgs e,
		Action<Control, int, int> indexChanged)
	{
		// A long list may change in thousands of events in a row, so the frequent ones shift the indexes and look no item up.
		Func<RealizedItem, int> getIndex = e.Action switch
		{
			NotifyCollectionChangedAction.Add => x => x.Index < e.NewStartingIndex
				? x.Index
				: x.Index + e.NewItems!.Count,
			NotifyCollectionChangedAction.Remove => x => GetIndexAfterRemoval(
				x.Index,
				e.OldStartingIndex,
				e.OldItems!.Count),
			_ => CreateIndexLookup(items)
		};

		List<Control> gone = [];

		List<ContainerIndexChangedEventArgs> changes = [];

		foreach ((Control container, RealizedItem realized) in _items.ToArray())
		{
			int index = getIndex(realized);

			if (index < 0)
			{
				_items.Remove(container);

				gone.Add(container);
			}
			else if (index != realized.Index)
			{
				_items[container] = realized with { Index = index };

				changes.Add(new(
					container,
					realized.Index,
					index));
			}
		}

		// Told once every container has its new index, so a listener that looks up another one finds it.
		foreach (ContainerIndexChangedEventArgs change in changes)
		{
			indexChanged(
				change.Container,
				change.OldIndex,
				change.NewIndex);
		}

		return gone;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a function that finds the index of an item in <paramref name="items" />; -1 for an item that is gone.
	/// </summary>
	private static Func<RealizedItem, int> CreateIndexLookup(IReadOnlyList<object?> items)
	{
		Dictionary<object, int> indexes = [with(ReferenceEqualityComparer.Instance)];

		for (int index = 0; index < items.Count; index++)
		{
			if (items[index] is { } item)
			{
				indexes.TryAdd(item, index);
			}
		}

		return x => x.Item is { } item && indexes.TryGetValue(item, out int index) ? index : -1;
	}

	/// <summary>
	/// Returns the index that an item at <paramref name="index" /> has after a removal; -1 for a removed item.
	/// </summary>
	private static int GetIndexAfterRemoval(
		int index,
		int removedStart,
		int removedCount)
	{
		if (index < removedStart)
		{
			return index;
		}

		return index < removedStart + removedCount ? -1 : index - removedCount;
	}
	#endregion
}
