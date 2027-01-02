using Avalonia.Controls;
using DataOrganizer.UI.Dto;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Header of the items at the top of a vertical list: it sticks to the top edge, over the items it heads, until the next
/// header pushes it out.
/// </summary>
internal sealed class StickyHeader
{
	#region Properties
	/// <summary>
	/// Type of the items that head those below them; <c>null</c> for a list without headers.
	/// </summary>
	public Type? ItemType { get; set; }
	#endregion

	#region Data
	/// <summary>
	/// Pseudo-class of the container of a header that is off its own place.
	/// </summary>
	private const string PseudoClass = ":sticky";

	/// <summary>
	/// Heights and starts of the items.
	/// </summary>
	private readonly ItemHeights _heights;

	/// <summary>
	/// Containers built for the items.
	/// </summary>
	private readonly RealizedItems _realized;

	/// <summary>
	/// Container of the header; <c>null</c> while it is at its own place.
	/// </summary>
	private Control? _container;

	/// <summary>
	/// Container of the topmost item under the header; <c>null</c> while the header is at its own place.
	/// </summary>
	private Control? _covered;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="StickyHeader" /> class.
	/// </summary>
	public StickyHeader(ItemHeights heights, RealizedItems realized)
	{
		_heights = heights;

		_realized = realized;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Index of the header of the item at <paramref name="index" />, itself for a header; -1 above the first header.
	/// </summary>
	public int FindIndex(IReadOnlyList<object?> items, int index)
	{
		if (ItemType is null)
		{
			return -1;
		}

		while (index >= 0 && !IsHeader(items[index]))
		{
			index--;
		}

		return index;
	}

	/// <summary>
	/// Returns the header and its place when <paramref name="e" />, not applied yet, removes the item right under it;
	/// <c>null</c> otherwise.
	/// </summary>
	public HeldContainer? FindUncovered(NotifyCollectionChangedEventArgs e)
	{
		return _container is { } container && _covered is { } covered && _realized.IsRemoved(covered, e)
			? new HeldContainer(container, container.Bounds.Top)
			: null;
	}

	/// <summary>
	/// Returns the top of the header at <paramref name="index" />, the one of the item at <paramref name="viewportTop" />:
	/// its own start, the top edge, or above the edge when the next header pushes it out.
	/// </summary>
	public double GetTop(
		IReadOnlyList<object?> items,
		int index,
		double viewportTop)
	{
		double top = Math.Max(_heights.GetStart(items, index), viewportTop);

		double height = _heights.GetHeight(items, index);

		// From the item at the edge, not from the header: there may be thousands of items between them.
		for (int next = _heights.IndexAt(items, top) + 1;
			next < items.Count && _heights.GetStart(items, next) < top + height;
			next++)
		{
			if (IsHeader(items[next]))
			{
				return _heights.GetStart(items, next) - height;
			}
		}

		return top;
	}

	/// <summary>
	/// Whether the item at <paramref name="index" /> is a header with items of its own below it.
	/// </summary>
	public bool HeadsItems(IReadOnlyList<object?> items, int index)
	{
		return index < items.Count - 1
			&& IsHeader(items[index])
			&& !IsHeader(items[index + 1]);
	}

	/// <summary>
	/// Whether <paramref name="container" /> is the header that is off its own place.
	/// </summary>
	public bool IsStuck(Control container) => ReferenceEquals(container, _container);

	/// <summary>
	/// Forgets a container that leaves its item.
	/// </summary>
	public void Release(Control container)
	{
		if (IsStuck(container))
		{
			Stick(null, null);
		}
		else if (ReferenceEquals(container, _covered))
		{
			_covered = null;
		}
	}

	/// <summary>
	/// Marks <paramref name="container" /> as the header that is off its own place, over <paramref name="covered" />;
	/// <c>null</c> for none.
	/// </summary>
	public void Stick(Control? container, Control? covered)
	{
		_covered = covered;

		if (ReferenceEquals(container, _container))
		{
			return;
		}

		SetSticky(_container, false);

		_container = container;

		SetSticky(container, true);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Puts the container of a header over the other items and gives it the pseudo-class, or takes both back.
	/// </summary>
	private static void SetSticky(Control? container, bool isSticky)
	{
		if (container is null)
		{
			return;
		}

		((IPseudoClasses)container.Classes).Set(PseudoClass, isSticky);

		container.ZIndex = isSticky ? 1 : 0;
	}

	/// <summary>
	/// Whether an item is a header.
	/// </summary>
	private bool IsHeader(object? item) => item is not null && item.GetType() == ItemType;
	#endregion
}
