using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Generators;
using Avalonia.Layout;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Items panel that builds a container for each item it shows and reuses the container of an item it no longer shows for
/// a new item of the same recycle key. Each item needs a container and must be an object of its own.
/// </summary>
internal abstract class RecyclingPanelBase : VirtualizingPanel
{
	#region Properties
	/// <summary>
	/// Containers built for items.
	/// </summary>
	protected RealizedItems Realized { get; } = new();
	#endregion

	#region Data
	/// <summary>
	/// Spare containers, hidden in the tree.
	/// </summary>
	private readonly ContainerPool _pool = new();
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override Control? ContainerFromIndex(int index) => Realized.GetContainer(index);

	/// <summary>
	/// Builds a container for an item: a spare one of its recycle key, else a new one.
	/// </summary>
	protected Control CreateContainer(object? item, int index)
	{
		ItemContainerGenerator generator = ItemContainerGenerator!;

		if (!generator.NeedsContainer(item, index, out object? recycleKey))
		{
			throw new InvalidOperationException(
				$"{GetType().Name} needs a container for every item, but item {index} is its own container.");
		}

		Control container;

		if (recycleKey is not null && _pool.TryTake(recycleKey, out Control? spare))
		{
			container = spare;

			container.SetCurrentValue(IsVisibleProperty, true);

			generator.PrepareItemContainer(
				container,
				item,
				index);

			InvalidateMeasureTowardsStaleElements(container);
		}
		else
		{
			container = generator.CreateContainer(item, index, recycleKey);

			if (recycleKey is not null)
			{
				_pool.Register(container, recycleKey);
			}

			generator.PrepareItemContainer(
				container,
				item,
				index);

			AddInternalChild(container);
		}

		Realized.Add(
			container,
			index,
			item);

		generator.ItemContainerPrepared(
			container,
			item,
			index);

		return container;
	}

	/// <inheritdoc />
	protected override IEnumerable<Control>? GetRealizedContainers() => Realized.Containers;

	/// <inheritdoc />
	protected override int IndexFromContainer(Control container) => Realized.GetIndex(container);

	/// <summary>
	/// Takes a container off its item: a spare one stays in the tree, hidden, as showing it again is far cheaper than
	/// adding it back; one without a recycle key leaves the tree.
	/// </summary>
	protected virtual void Recycle(Control container)
	{
		Realized.Remove(container);

		ItemContainerGenerator!.ClearItemContainer(container);

		if (_pool.TryReturn(container))
		{
			container.SetCurrentValue(IsVisibleProperty, false);
		}
		else
		{
			RemoveInternalChild(container);
		}
	}

	/// <summary>
	/// Takes the spare containers out of the tree.
	/// </summary>
	protected void RemoveSpares()
	{
		foreach (Control spare in _pool.TakeSpares())
		{
			RemoveInternalChild(spare);
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Invalidates the measure of the elements on the way from <paramref name="container" /> down to each shown element of
	/// it whose measure is out of date, so that measuring the container measures those elements too.
	/// </summary>
	private static void InvalidateMeasureTowardsStaleElements(Control container)
	{
		// A size that changed deep inside the view, by the new item or while the view was hidden, reaches its ancestors only
		// once the layout measures that element, after the panel: the panel would take the old height and measure again.
		foreach (Visual visual in container.GetVisualDescendants())
		{
			if (visual is not Layoutable { IsMeasureValid: false, IsEffectivelyVisible: true })
			{
				continue;
			}

			for (Visual? ancestor = visual.GetVisualParent();
				ancestor is Layoutable { IsMeasureValid: true } layoutable;
				ancestor = ancestor.GetVisualParent())
			{
				layoutable.InvalidateMeasure();

				if (ReferenceEquals(ancestor, container))
				{
					break;
				}
			}
		}
	}
	#endregion
}
