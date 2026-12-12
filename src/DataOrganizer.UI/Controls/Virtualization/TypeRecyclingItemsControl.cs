using Avalonia.Controls;
using System;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Items control whose containers keep the view built from <see cref="ItemsControl.ItemTemplate" /> and are reused for
/// items of the same type, so a scrolled list rebinds views instead of building them. Every item gets a container.
/// </summary>
internal sealed class TypeRecyclingItemsControl : ItemsControl
{
	#region Properties
	/// <inheritdoc />
	protected override Type StyleKeyOverride => typeof(ItemsControl);
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new ItemViewDecorator();

	/// <inheritdoc />
	protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
	{
		recycleKey = item?.GetType();

		return true;
	}

	/// <inheritdoc />
	protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
	{
		// A reused container keeps its view: the data context, set before this call, rebinds the view to the item.
		if (container is ItemViewDecorator decorator)
		{
			decorator.Child ??= ItemTemplate?.Build(item);
		}
	}
	#endregion
}
