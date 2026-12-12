using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;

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
	/// Returns a template that shows an item as a border as high as the item; a reused border follows the item it shows.
	/// </summary>
	public static FuncDataTemplate<SizedItem> CreateSizedItemTemplate()
	{
		return new FuncDataTemplate<SizedItem>(static (_, _) =>
		{
			Border border = new();

			border.Bind(
				Layoutable.HeightProperty,
				border
					.GetObservable(StyledElement.DataContextProperty)
					.OfType<SizedItem>()
					.Select(static x => x.Height));

			return border;
		});
	}
	#endregion
}
