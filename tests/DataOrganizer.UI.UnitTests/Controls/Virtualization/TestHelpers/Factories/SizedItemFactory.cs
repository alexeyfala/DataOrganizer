using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;

/// <summary>
/// Builds the items of the tests of virtualizing lists and the view that shows them.
/// </summary>
internal static class SizedItemFactory
{
	#region Methods
	/// <summary>
	/// Returns a template that shows an item as a border inside another border, the inner one as high as the item: a view
	/// whose height changes deep inside when it shows another item.
	/// </summary>
	public static FuncDataTemplate<SizedItem> CreateNestedSizedItemTemplate()
	{
		return new FuncDataTemplate<SizedItem>(static (_, _) =>
		{
			Border inner = new();

			inner.Bind(Layoutable.HeightProperty, new ReflectionBinding(nameof(SizedItem.Height)));

			return new Border
			{
				Child = inner
			};
		});
	}

	/// <summary>
	/// Returns a header of a height.
	/// </summary>
	public static SizedHeader CreateSizedHeader(double height = 10.0) => new() { Height = height };

	/// <summary>
	/// Returns an item of a height.
	/// </summary>
	public static SizedItem CreateSizedItem(double height = 10.0) => new() { Height = height };

	/// <summary>
	/// Returns one item for each height, in order.
	/// </summary>
	public static SizedItem[] CreateSizedItems(params IEnumerable<double> heights) => [.. heights.Select(CreateSizedItem)];

	/// <summary>
	/// Returns a template that shows an item as a focusable border as high as the item; the border follows the item it
	/// shows and its height.
	/// </summary>
	public static FuncDataTemplate<SizedItem> CreateSizedItemTemplate()
	{
		return new FuncDataTemplate<SizedItem>(static (_, _) =>
		{
			Border border = new()
			{
				Focusable = true
			};

			border.Bind(Layoutable.HeightProperty, new ReflectionBinding(nameof(SizedItem.Height)));

			return border;
		});
	}

	/// <summary>
	/// Returns the items of sections: in each a header of a height, then one item for each of the other heights, in order.
	/// </summary>
	public static SizedItem[] CreateSizedSections(
		int count,
		double headerHeight,
		params IEnumerable<double> heights)
	{
		return [.. Enumerable.Range(0, count).SelectMany(_ => CreateSizedItems(heights).Prepend(CreateSizedHeader(headerHeight)))];
	}
	#endregion
}
