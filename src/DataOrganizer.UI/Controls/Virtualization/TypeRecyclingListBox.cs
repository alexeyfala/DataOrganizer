using Avalonia.Controls;
using System;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// List box whose containers keep the view built for them and are reused for items of the same type, so a scrolled list
/// rebinds views instead of building them. Every item gets a container.
/// </summary>
internal sealed class TypeRecyclingListBox : ListBox
{
	#region Properties
	/// <inheritdoc />
	protected override Type StyleKeyOverride => typeof(ListBox);
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void ClearContainerForItemOverride(Control element)
	{
		// The base is skipped on purpose: it takes the content off the container, and the view built for it is lost.
		element.ClearValue(IsSelectedProperty);
	}

	/// <inheritdoc />
	protected override bool NeedsContainerOverride(
		object? item,
		int index,
		out object? recycleKey)
	{
		recycleKey = item?.GetType();

		return true;
	}

	/// <inheritdoc />
	protected override void PrepareContainerForItemOverride(
		Control container,
		object? item,
		int index)
	{
		base.PrepareContainerForItemOverride(
			container,
			item,
			index);

		// A reused container still holds its previous item, which the base leaves alone as a content set by hand.
		container.SetCurrentValue(ContentControl.ContentProperty, item);
	}
	#endregion
}
