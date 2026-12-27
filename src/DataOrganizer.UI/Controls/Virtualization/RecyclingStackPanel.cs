using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Vertical panel that builds every item and reuses the container of an item gone for a new item of the same recycle key
/// that comes before the next measure; the spare containers that measure does not reuse leave the tree.
/// </summary>
internal sealed class RecyclingStackPanel : RecyclingPanelBase
{
	#region Data
	/// <summary>
	/// Containers of the items in their order, as the last measure built them.
	/// </summary>
	private Control[] _ordered = [];
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override Size ArrangeOverride(Size finalSize)
	{
		double y = 0.0;

		foreach (Control container in _ordered)
		{
			container.Arrange(new Rect(
				0.0,
				y,
				finalSize.Width,
				container.DesiredSize.Height));

			y += container.DesiredSize.Height;
		}

		return finalSize;
	}

	/// <inheritdoc />
	protected override IInputElement? GetControl(
		NavigationDirection direction,
		IInputElement? from,
		bool wrap)
	{
		// No key moves the focus from item to item: the containers take none.
		return null;
	}

	/// <inheritdoc />
	protected override Size MeasureOverride(Size availableSize)
	{
		IReadOnlyList<object?> items = Items;

		Control?[] built = new Control?[items.Count];

		foreach (Control container in Realized.Containers)
		{
			built[Realized.GetIndex(container)] = container;
		}

		Control[] ordered = new Control[items.Count];

		Size childSize = new(availableSize.Width, double.PositiveInfinity);

		double width = 0.0;

		double height = 0.0;

		for (int index = 0; index < items.Count; index++)
		{
			Control container = built[index] ?? CreateContainer(items[index], index);

			container.Measure(childSize);

			width = Math.Max(width, container.DesiredSize.Width);

			height += container.DesiredSize.Height;

			ordered[index] = container;
		}

		_ordered = ordered;

		// A group view that takes another group gets the records of the new one right after the old ones go, so it reuses
		// their views; the views it does not need do not stay hidden for good.
		RemoveSpares();

		return new Size(width, height);
	}

	/// <inheritdoc />
	protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
	{
		// The containers of the items gone become spares, the others stay with their items.
		foreach (Control container in Realized.Renumber(items, e, ItemContainerGenerator!.ItemContainerIndexChanged))
		{
			Recycle(container);
		}

		InvalidateMeasure();
	}

	/// <inheritdoc />
	protected override Control? ScrollIntoView(int index)
	{
		Control? container = ContainerFromIndex(index);

		container?.BringIntoView();

		return container;
	}
	#endregion
}
