using Avalonia.Layout;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Heights of the items of a vertical list and the start of each item: a measured height, else the average of the
/// measured ones. Items are told apart by reference, so each must be an object of its own.
/// </summary>
internal sealed class ItemHeights
{
	#region Properties
	/// <summary>
	/// Device pixels in one unit of the layout, the grid that the height of an unmeasured item is rounded to.
	/// </summary>
	public double LayoutScale
	{
		get;
		set
		{
			if (field.Equals(value))
			{
				return;
			}

			field = value;

			_areStartsValid = false;
		}
	} = 1.0;

	/// <summary>
	/// Height of an item that is not measured: the average of the measured ones, in whole device pixels.
	/// </summary>
	private double Estimate => LayoutHelper.RoundLayoutValue(
		_heights.Count == 0 ? InitialEstimate : _measuredSum / _heights.Count,
		LayoutScale);
	#endregion

	#region Data
	/// <summary>
	/// Height of an item while no item is measured.
	/// </summary>
	private const double InitialEstimate = 40.0;

	/// <summary>
	/// Measured height of each item.
	/// </summary>
	private readonly Dictionary<object, double> _heights = [with(ReferenceEqualityComparer.Instance)];

	/// <summary>
	/// <c>False</c> while <see cref="_starts" /> do not follow the heights or the order of the items.
	/// </summary>
	private bool _areStartsValid;

	/// <summary>
	/// Sum of the measured heights.
	/// </summary>
	private double _measuredSum;

	/// <summary>
	/// Start of each item, and the end of the list last.
	/// </summary>
	private double[] _starts = [0.0];
	#endregion

	#region Methods
	/// <summary>
	/// Takes a change of the list into account: forgets the heights of the items it removed.
	/// </summary>
	public void ApplyChange(NotifyCollectionChangedEventArgs e)
	{
		_areStartsValid = false;

		if (e.Action == NotifyCollectionChangedAction.Reset)
		{
			_heights.Clear();

			_measuredSum = 0.0;

			return;
		}

		// A moved item keeps its height.
		if (e.Action == NotifyCollectionChangedAction.Move || e.OldItems is null)
		{
			return;
		}

		foreach (object? item in e.OldItems)
		{
			if (item is not null && _heights.Remove(item, out double height))
			{
				_measuredSum -= height;
			}
		}
	}

	/// <summary>
	/// Height of the whole list.
	/// </summary>
	public double GetExtent(IReadOnlyList<object?> items)
	{
		EnsureStarts(items);

		return _starts[items.Count];
	}

	/// <summary>
	/// Height of an item: the measured one, else the average of the measured heights in whole device pixels.
	/// </summary>
	public double GetHeight(object? item) => item is not null && _heights.TryGetValue(item, out double height) ? height : Estimate;

	/// <summary>
	/// Distance from the top of the list to the top edge of the item at <paramref name="index" />.
	/// </summary>
	public double GetStart(IReadOnlyList<object?> items, int index)
	{
		EnsureStarts(items);

		return _starts[index];
	}

	/// <summary>
	/// Index of the item at <paramref name="offset" /> from the top of the list: the first or the last item for an offset
	/// outside it, -1 for an empty list.
	/// </summary>
	public int IndexAt(IReadOnlyList<object?> items, double offset)
	{
		if (items.Count == 0)
		{
			return -1;
		}

		EnsureStarts(items);

		int index = Array.BinarySearch(_starts, 0, items.Count, offset);

		// Not found: ~index is the first item that starts past the offset, item 0 for an offset above the list.
		if (index < 0)
		{
			index = ~index - 1;
		}

		return Math.Max(index, 0);
	}

	/// <summary>
	/// Keeps the measured height of an item.
	/// </summary>
	public void SetHeight(object item, double height)
	{
		if (_heights.TryGetValue(item, out double old))
		{
			if (old.Equals(height))
			{
				return;
			}

			_measuredSum -= old;
		}

		_heights[item] = height;

		_measuredSum += height;

		_areStartsValid = false;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Sums the heights into the starts of the items, unless the starts still follow them.
	/// </summary>
	private void EnsureStarts(IReadOnlyList<object?> items)
	{
		if (_areStartsValid && _starts.Length == items.Count + 1)
		{
			return;
		}

		if (_starts.Length != items.Count + 1)
		{
			_starts = new double[items.Count + 1];
		}

		double estimate = Estimate;

		double start = 0.0;

		for (int index = 0; index < items.Count; index++)
		{
			_starts[index] = start;

			start += items[index] is { } item && _heights.TryGetValue(item, out double height) ? height : estimate;
		}

		_starts[items.Count] = start;

		_areStartsValid = true;
	}
	#endregion
}
