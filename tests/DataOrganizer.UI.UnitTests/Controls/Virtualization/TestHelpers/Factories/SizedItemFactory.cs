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
	#endregion
}
