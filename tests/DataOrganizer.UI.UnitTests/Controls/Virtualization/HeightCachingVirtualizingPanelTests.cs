using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="HeightCachingVirtualizingPanel" /> type.
/// </summary>
[TestFixture]
internal sealed class HeightCachingVirtualizingPanelTests
{
	#region Data
	/// <summary>
	/// Height of the items and of the headers of a list of even ones, where the estimate is the height itself.
	/// </summary>
	private const double EvenHeight = 30.0;

	/// <summary>
	/// Height of a header, above the average of the items, so that one that is not measured yet takes another height.
	/// </summary>
	private const double HeaderHeight = 60.0;

	/// <summary>
	/// Number of the items in the list.
	/// </summary>
	private const int ItemCount = 100;

	/// <summary>
	/// Distance by which a step of a scroll moves the list.
	/// </summary>
	private const double ScrollStep = 30.0;

	/// <summary>
	/// Number of the items below each header.
	/// </summary>
	private const int SectionItemCount = 30;

	/// <summary>
	/// Index of the item at the top of a list scrolled into its depth; it is high enough to be the only item near the top
	/// edge, which the scroll presenter takes as its anchor.
	/// </summary>
	private const int TopIndex = 43;

	/// <summary>
	/// Height of the window that shows the list.
	/// </summary>
	private const double WindowHeight = 300.0;

	/// <summary>
	/// Width of the window that shows the list.
	/// </summary>
	private const double WindowWidth = 200.0;

	/// <summary>
	/// Distance from the top edge of the item at the top to the top of the list.
	/// </summary>
	private const double WithinOffset = 10.0;

	/// <summary>
	/// Heights of the items, five different ones in turn.
	/// </summary>
	private static readonly double[] Heights = [.. Enumerable.Range(0, ItemCount).Select(static x => 20.0 + (15.0 * (x % 5)))];

	/// <summary>
	/// Heights of the items below each header, in all higher than the window; the last one is lower than the header.
	/// </summary>
	private static readonly double[] SectionHeights = [.. Enumerable.Range(0, SectionItemCount).Select(static x => 80.0 - (15.0 * (x % 5)))];
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ArrangeOverride" />: a header brought to its own place at the top edge, where at
	/// a fractional display scale it starts up to a rounding error, is not held, nor is the one above it.
	/// </summary>
	[AvaloniaTest]
	public void ArrangeOverride_Holds_No_Header_While_One_Starts_At_The_Top([Values(1.25, 1.5, 1.75)] double scale)
	{
		// Arrange
		double[] heights = [21.0, 21.0, 21.0];

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(60, 21.0, heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		window.SetRenderScaling(scale);

		window.UpdateLayout();

		// The layout gives an item whole device pixels.
		double height = Math.Ceiling(21.0 * scale) / scale;

		List<int> misses = [];

		// Act
		for (int section = 1; section <= 50; section++)
		{
			int index = section * (heights.Length + 1);

			scrollViewer.Offset = new Vector(0.0, (index + 2) * height);

			scrollViewer.UpdateLayout();

			list
				.ContainerFromIndex(index)!
				.BringIntoView();

			scrollViewer.UpdateLayout();

			if (list.GetRealizedContainers().Any(static x => x.Classes.Contains(":sticky")))
			{
				misses.Add(section);
			}
		}

		// Assert
		misses
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ArrangeOverride" />: each item starts where the heights of the items above it
	/// end.
	/// </summary>
	[AvaloniaTest]
	public void ArrangeOverride_Places_Each_Item_Below_The_Items_Above()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		// Act
		Show(scrollViewer);

		// Assert
		double?[] tops = [.. Enumerable.Range(0, 5).Select(x => FindTop(list, scrollViewer, x))];

		tops
			.Should()
			.Equal(0.0, 20.0, 55.0, 105.0, 170.0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ArrangeOverride" />: the header of the items at the top is held at the top
	/// edge, goes out above it as the next header comes, and is back at its own place once that is in view.
	/// </summary>
	[AvaloniaTest]
	[TestCase(-50.0, 50.0, false)]
	[TestCase(400.0, 0.0, true)]
	[TestCase(920.0, -20.0, true)]
	public void ArrangeOverride_Places_The_Header_Of_The_Items_At_The_Top(
		double distance,
		double expectedTop,
		bool isSticky)
	{
		// Arrange
		const int headerIndex = SectionItemCount + 1;

		const double headerStart = headerIndex * EvenHeight;

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(4, EvenHeight, Enumerable.Repeat(EvenHeight, SectionItemCount)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// The header is held before the act, so the first case brings it back.
		scrollViewer.Offset = new Vector(0.0, headerStart + 100.0);

		scrollViewer.UpdateLayout();

		// Act
		scrollViewer.Offset = new Vector(0.0, headerStart + distance);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, headerIndex)
			.Should()
			.Be(expectedTop);

		list.ContainerFromIndex(headerIndex)!.Classes.Contains(":sticky")
			.Should()
			.Be(isSticky);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ArrangeOverride" />: a container that was held at the top and now shows
	/// another header at its own place is not marked as held.
	/// </summary>
	[AvaloniaTest]
	public void ArrangeOverride_Takes_The_Mark_Off_A_Header_That_Shows_Another_Item()
	{
		// Arrange
		const int sectionLength = SectionItemCount + 1;

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(10, EvenHeight, Enumerable.Repeat(EvenHeight, SectionItemCount)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.Offset = new Vector(0.0, 400.0);

		scrollViewer.UpdateLayout();

		Control held = list.ContainerFromIndex(0)!;

		// A jump builds the header it comes to before the one it leaves goes to the pool.
		scrollViewer.Offset = new Vector(0.0, (3 * sectionLength * EvenHeight) + 400.0);

		scrollViewer.UpdateLayout();

		// Act
		// The header of the sixth section is in the middle of the window.
		scrollViewer.Offset = new Vector(0.0, (5 * sectionLength * EvenHeight) - (WindowHeight / 2.0));

		scrollViewer.UpdateLayout();

		// Assert
		list.IndexFromContainer(held)
			.Should()
			.Be(5 * sectionLength);

		held.Classes
			.Should()
			.NotContain(":sticky");

		held.ZIndex
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="Control.RequestBringIntoViewEvent" />: a request for a held header that comes while a layout waits builds no
	/// items between its place and the shown ones, of which there may be thousands.
	/// </summary>
	[AvaloniaTest]
	public void BringIntoView_Of_A_Held_Header_Before_A_Layout_Builds_Only_The_Shown_Items()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(1, EvenHeight, Enumerable.Repeat(EvenHeight, 1000)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		int count = list
			.GetRealizedContainers()
			.Count();

		scrollViewer.Offset = new Vector(0.0, 900 * EvenHeight);

		scrollViewer.UpdateLayout();

		sut.InvalidateMeasure();

		// Act
		list
			.ContainerFromIndex(0)!
			.BringIntoView();

		scrollViewer.UpdateLayout();

		// Assert
		// The shown items before and after the act, each with one more at an edge, and the header.
		sut.Children.Count
			.Should()
			.BeLessThanOrEqualTo((2 * count) + 3);
	}

	/// <summary>
	/// <see cref="Control.RequestBringIntoViewEvent" />: a header held at the top comes into view at its own place, also when the
	/// items between that place and the shown ones are not measured yet.
	/// </summary>
	[AvaloniaTest]
	public void BringIntoView_Of_A_Held_Header_Leads_To_Its_Own_Place()
	{
		// Arrange
		const int headerIndex = SectionItemCount + 1;

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(8, HeaderHeight, SectionHeights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.ScrollToEnd();

		scrollViewer.UpdateLayout();

		// The first item of the section lies above the shown ones and is not built; the third one is still shown after the act.
		list.ScrollIntoView(headerIndex + 3);

		// Act
		list
			.ContainerFromIndex(headerIndex)!
			.BringIntoView();

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, headerIndex)
			.Should()
			.Be(0.0);

		FindTop(list, scrollViewer, headerIndex + 1)
			.Should()
			.Be(HeaderHeight);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.GetControl" />: the next item down gets its container, brought into view.
	/// </summary>
	[AvaloniaTest]
	public void GetControl_Down_Gives_The_Container_Of_The_Next_Item()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// The last item shown at the top of the list.
		Control from = list.ContainerFromIndex(6)!;

		// Act
		IInputElement? next = ((INavigableContainer)sut).GetControl(NavigationDirection.Down, from, false);

		// Assert
		list.IndexFromContainer((Control)next!)
			.Should()
			.Be(7);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.GetControl" />: the first item, a header held at the top over its items,
	/// comes into view at its own place, the very start of the list.
	/// </summary>
	[AvaloniaTest]
	public void GetControl_First_Shows_A_Held_Header_At_Its_Own_Place()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(2, HeaderHeight, SectionHeights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, 15);

		// Act
		_ = ((INavigableContainer)sut).GetControl(NavigationDirection.First, null, false);

		scrollViewer.UpdateLayout();

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.GetControl" />: up from the first item goes to the last one only when the
	/// navigation wraps.
	/// </summary>
	[AvaloniaTest]
	public void GetControl_Up_From_The_First_Item_Wraps_To_The_Last_One([Values] bool wrap)
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		Control first = list.ContainerFromIndex(0)!;

		// Act
		IInputElement? previous = ((INavigableContainer)sut).GetControl(NavigationDirection.Up, first, wrap);

		// Assert
		int? index = previous is Control control ? list.IndexFromContainer(control) : null;

		index
			.Should()
			.Be(wrap ? ItemCount - 1 : null);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the items fill the whole viewport after a jump from
	/// items taller than the rest to a place past the end of the item that the estimate puts there, its margin aside.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Fills_The_Viewport_After_A_Jump_From_Taller_Items([Values(0.0, 4.0)] double margin)
	{
		// Arrange
		// The window shows only items of 26 px, so the others take this height as the estimate.
		double[] heights = [.. Enumerable.Repeat(26.0, 20), .. Enumerable.Repeat(21.0, 1000)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemContainerTheme = new ControlTheme(typeof(ItemViewDecorator))
			{
				Setters =
				{
					new Setter(Layoutable.MarginProperty, new Thickness(0.0, 0.0, 0.0, margin))
				}
			},
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		// The item 500 by the estimate, 23 px into it: 2 px past its real end.
		scrollViewer.Offset = new Vector(0.0, (500 * (26.0 + margin)) + 23.0);

		scrollViewer.UpdateLayout();

		// Assert
		double[] tops = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(default, scrollViewer)!.Value.Y)];

		double[] bottoms = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(new Point(0.0, x.Bounds.Height + margin), scrollViewer)!.Value.Y)];

		tops.Min()
			.Should()
			.BeLessThanOrEqualTo(0.0);

		bottoms.Max()
			.Should()
			.BeGreaterThanOrEqualTo(scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the items fill the whole viewport after a jump on
	/// a display of another scale, where the heights measured before are no whole device pixels.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Fills_The_Viewport_After_A_Jump_On_A_Display_Of_Another_Scale()
	{
		// Arrange
		// The window shows only items of 26 px, so the others take this height as the estimate.
		double[] heights = [.. Enumerable.Repeat(26.0, 40), .. Enumerable.Repeat(21.0, 1000)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		// Five items leave the view and keep the heights measured here, 162.5 device pixels of the other display.
		scrollViewer.Offset = new Vector(0.0, 130.0);

		scrollViewer.UpdateLayout();

		window.SetRenderScaling(1.25);

		window.UpdateLayout();

		// Act
		// There the items take 33 and 27 device pixels: the item 304 by the estimate ends half a pixel below the top edge.
		scrollViewer.Offset = new Vector(0.0, (162.0 + (299 * 33.0) + 27.0) / 1.25);

		scrollViewer.UpdateLayout();

		// Assert
		double[] tops = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(default, scrollViewer)!.Value.Y)];

		double[] bottoms = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(new Point(0.0, x.Bounds.Height), scrollViewer)!.Value.Y)];

		tops.Min()
			.Should()
			.BeLessThanOrEqualTo(0.0);

		bottoms.Max()
			.Should()
			.BeGreaterThanOrEqualTo(scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the items fill the whole viewport after a jump, at a
	/// fractional display scale, to the very end of the item that the estimate puts there.
	/// </summary>
	[AvaloniaTest]
	[TestCase(1.25, 800)]
	[TestCase(1.5, 300)]
	[TestCase(1.75, 300)]
	public void MeasureOverride_Fills_The_Viewport_After_A_Jump_To_The_End_Of_An_Item(double scale, int index)
	{
		// Arrange
		// The window shows only items of 26 px, so the others take this height as the estimate.
		double[] heights = [.. Enumerable.Repeat(26.0, 20), .. Enumerable.Repeat(21.0, 1000)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		window.SetRenderScaling(scale);

		window.UpdateLayout();

		// The layout gives an item whole device pixels.
		double estimate = Math.Ceiling(26.0 * scale) / scale;

		double height = Math.Ceiling(21.0 * scale) / scale;

		// Act
		// The offset is a part of a device pixel past the end of the item, which the sum of the heights, with its error, puts just
		// below the edge.
		scrollViewer.Offset = new Vector(0.0, (index * estimate) + height + (0.3 / scale));

		scrollViewer.UpdateLayout();

		// Assert
		double[] tops = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(default, scrollViewer)!.Value.Y)];

		double[] bottoms = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(new Point(0.0, x.Bounds.Height), scrollViewer)!.Value.Y)];

		tops.Min()
			.Should()
			.BeLessThanOrEqualTo(0.0);

		bottoms.Max()
			.Should()
			.BeGreaterThanOrEqualTo(scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: after a jump to the middle of the list the items fill
	/// the whole viewport.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Fills_The_Viewport_After_A_Jump_To_The_Middle()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		scrollViewer.Offset = new Vector(0.0, scrollViewer.Extent.Height / 2.0);

		scrollViewer.UpdateLayout();

		// Assert
		double[] tops = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(default, scrollViewer)!.Value.Y)];

		double[] bottoms = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(new Point(0.0, x.Bounds.Height), scrollViewer)!.Value.Y)];

		tops.Min()
			.Should()
			.BeLessThanOrEqualTo(0.0);

		bottoms.Max()
			.Should()
			.BeGreaterThanOrEqualTo(scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the items fill the whole viewport after a page up, at a
	/// fractional display scale, from the start of an item, which then starts at the bottom edge up to a rounding error.
	/// </summary>
	[AvaloniaTest]
	[TestCase(1.5, 350)]
	[TestCase(1.5, 703)]
	[TestCase(1.75, 699)]
	public void MeasureOverride_Fills_The_Viewport_After_A_Page_Up_From_The_Start_Of_An_Item(double scale, int index)
	{
		// Arrange
		// The window shows only items of 26 px, so the others take this height as the estimate.
		double[] heights = [.. Enumerable.Repeat(26.0, 20), .. Enumerable.Repeat(21.0, 1000)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		window.SetRenderScaling(scale);

		window.UpdateLayout();

		// The layout gives an item whole device pixels.
		double estimate = Math.Ceiling(26.0 * scale) / scale;

		scrollViewer.Offset = new Vector(0.0, index * estimate);

		scrollViewer.UpdateLayout();

		// Act
		scrollViewer.PageUp();

		scrollViewer.UpdateLayout();

		// Assert
		double[] tops = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(default, scrollViewer)!.Value.Y)];

		double[] bottoms = [.. list.GetRealizedContainers().Select(x => x.TranslatePoint(new Point(0.0, x.Bounds.Height), scrollViewer)!.Value.Y)];

		tops.Min()
			.Should()
			.BeLessThanOrEqualTo(0.0);

		bottoms.Max()
			.Should()
			.BeGreaterThanOrEqualTo(scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the spare containers stay in the tree, hidden, and only
	/// the containers of the shown items are visible.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Hides_The_Spare_Containers_In_The_Tree()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		scrollViewer.Offset = new Vector(0.0, 1000.0);

		scrollViewer.UpdateLayout();

		// Assert
		Control[] hidden = [.. sut.Children.Where(static x => !x.IsVisible)];

		hidden
			.Should()
			.NotBeEmpty();

		hidden.Where(x => list.IndexFromContainer(x) >= 0)
			.Should()
			.HaveCount(0);

		sut.Children.Count(static x => x.IsVisible)
			.Should()
			.Be(list.GetRealizedContainers().Count());
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the container of the focused item stays built while the
	/// item is scrolled out of view, and keeps the focus.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_The_Focused_Item_Built()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		Control view = ((ItemViewDecorator)list.ContainerFromIndex(1)!).Child!;

		view.Focus();

		// Act
		scrollViewer.Offset = new Vector(0.0, 2500.0);

		scrollViewer.UpdateLayout();

		// Assert
		list.ContainerFromIndex(1)
			.Should()
			.NotBeNull();

		window.FocusManager!.GetFocusedElement()
			.Should()
			.BeSameAs(view);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the hidden spare containers stay out of UI Automation.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_The_Spare_Containers_Out_Of_UI_Automation()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		// A text block, unlike a border, is an element of UI Automation.
		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = new FuncDataTemplate<SizedItem>(static (_, _) => new TextBlock
			{
				Height = 30.0,
				Text = "Item"
			})
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.Offset = new Vector(0.0, 1000.0);

		scrollViewer.UpdateLayout();

		// Act
		IReadOnlyList<AutomationPeer> peers = ControlAutomationPeer
			.CreatePeerForElement(sut)
			.GetChildren();

		// Assert
		peers
			.Should()
			.HaveCount(list.GetRealizedContainers().Count());

		sut.Children
			.Should()
			.HaveCountGreaterThan(peers.Count);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: an item above the top that grows, here the focused one
	/// kept built, leaves the item at the top where it is.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_The_Top_Item_When_An_Item_Above_Grows()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(Heights);

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		((ItemViewDecorator)list.ContainerFromIndex(1)!)
			.Child!
			.Focus();

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items[1].Height += 40.0;

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: an item below the top that grows leaves the item at the
	/// top where it is.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_The_Top_Item_When_An_Item_Below_Grows()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(Heights);

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items[TopIndex + 2].Height += 40.0;

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the last item that grows in a list scrolled to its end
	/// leaves the item at the top where it is: only a scroll holds the end.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_The_Top_Item_When_An_Item_Grows_At_The_End()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(Heights);

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.ScrollToEnd();

		scrollViewer.UpdateLayout();

		(int topIndex, double top) = FindTopItem(list, scrollViewer);

		// Act
		items[ItemCount - 1].Height += 40.0;

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, topIndex)
			.Should()
			.BeApproximately(top, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: a narrower list, whose items wrap into more lines and
	/// grow, keeps the item at the top where it is.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Keeps_The_Top_Item_When_The_Width_Changes()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		// Six cells of 40 px wrap into two rows of 20 px at the width of the window, and into three at half of it.
		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = new FuncDataTemplate<SizedItem>(static (_, _) =>
			{
				WrapPanel cells = new()
				{
					Orientation = Orientation.Horizontal
				};

				for (int index = 0; index < 6; index++)
				{
					cells.Children.Add(new Border
					{
						Height = 20.0,
						Width = 40.0
					});
				}

				return cells;
			})
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		window.Width = WindowWidth / 2.0;

		window.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: a scroll that takes a header off its own place moves its
	/// items by the step exactly, also when it measures an item that comes into view.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Moves_The_Items_By_The_Step_As_A_Header_Leaves_Its_Place()
	{
		// Arrange
		const int headerIndex = SectionItemCount + 1;

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(8, HeaderHeight, SectionHeights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.ScrollToEnd();

		scrollViewer.UpdateLayout();

		list.ScrollIntoView(headerIndex);

		// Act
		// The first item that is not built yet starts 10 px below the window.
		scrollViewer.Offset += new Vector(0.0, 12.0);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, headerIndex)
			.Should()
			.Be(0.0);

		FindTop(list, scrollViewer, headerIndex + 1)
			.Should()
			.Be(HeaderHeight - 12.0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: a scroll through sections moves the items at their own
	/// places by the step exactly, also as a header leaves its place for the top edge, goes out or comes back while other
	/// items get measured.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Moves_The_Items_By_The_Step_Under_The_Headers([Values(-7.0, 7.0)] double step)
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(3, HeaderHeight, SectionHeights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		if (step < 0.0)
		{
			scrollViewer.ScrollToEnd();

			scrollViewer.UpdateLayout();
		}

		List<string> misses = [];

		// Act
		for (int count = 0; count < 1000; count++)
		{
			double offset = scrollViewer.Offset.Y + step;

			if (offset < 0.0 || offset > scrollViewer.Extent.Height - scrollViewer.Viewport.Height)
			{
				break;
			}

			Dictionary<int, double> tops = FindOwnTops(list, scrollViewer);

			scrollViewer.Offset = new Vector(0.0, offset);

			scrollViewer.UpdateLayout();

			Dictionary<int, double> movedTops = FindOwnTops(list, scrollViewer);

			misses.AddRange(tops
				.Where(x => movedTops.TryGetValue(x.Key, out double moved) && Math.Abs(moved - x.Value + step) > 0.5)
				.Select(x => $"at {offset} item {x.Key}: {x.Value} to {movedTops[x.Key]}"));
		}

		// Assert
		misses
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: a scroll up from the depth of the list moves the shown
	/// items by the step exactly, though the items above get measured on the way, and ends with item 0 at the very top.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Moves_The_Items_By_The_Step_Up_From_The_Depth()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, 80);

		List<string> misses = [];

		// Act
		for (int step = 0; step < 1000 && scrollViewer.Offset.Y > 0.0; step++)
		{
			(int index, double top) = FindTopItem(list, scrollViewer);

			double offset = Math.Max(0.0, scrollViewer.Offset.Y - ScrollStep);

			double expected = top + scrollViewer.Offset.Y - offset;

			scrollViewer.Offset = new Vector(0.0, offset);

			scrollViewer.UpdateLayout();

			double? moved = FindTop(list, scrollViewer, index);

			if (moved is null || Math.Abs(moved.Value - expected) > 0.5)
			{
				misses.Add($"item {index}: {top} to {moved} instead of {expected}");
			}
		}

		// Assert
		misses
			.Should()
			.HaveCount(0);

		FindTop(list, scrollViewer, 0)
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: an average height half way between two pixels leaves
	/// the shown items next to each other, and one scroll to the end reaches the end of the extent.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Places_The_Items_On_Whole_Pixels()
	{
		// Arrange
		// The top measures 15 items of 20 px and the end 15 items of 21 px, and the 33 items between them take the average of
		// 20.5 px: the items of the end start half way between pixels, where the layout rounds each to the even one.
		double[] heights = [.. Enumerable.Repeat(20.0, 48), .. Enumerable.Repeat(21.0, 15)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		scrollViewer.ScrollToEnd();

		scrollViewer.UpdateLayout();

		// Assert
		Control[] shown = [.. list.GetRealizedContainers().OrderBy(list.IndexFromContainer)];

		List<string> misses = [];

		for (int index = 1; index < shown.Length; index++)
		{
			double gap = shown[index].Bounds.Top - shown[index - 1].Bounds.Bottom;

			if (Math.Abs(gap) > 0.01)
			{
				misses.Add($"item {list.IndexFromContainer(shown[index])}: {gap}");
			}
		}

		misses
			.Should()
			.HaveCount(0);

		scrollViewer.Offset.Y
			.Should()
			.BeApproximately(scrollViewer.Extent.Height - scrollViewer.Viewport.Height, 0.01);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: one scroll to the end, or one offset set to the end of
	/// the extent the estimate gives, brings the bottom of the last item to the bottom of the viewport.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Reaches_The_End_At_Once([Values] bool isScrolledToEnd)
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		if (isScrolledToEnd)
		{
			scrollViewer.ScrollToEnd();
		}
		else
		{
			scrollViewer.Offset = new Vector(0.0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
		}

		scrollViewer.UpdateLayout();

		// Assert
		(FindTop(list, scrollViewer, ItemCount - 1) + Heights[ItemCount - 1])
			.Should()
			.BeApproximately(scrollViewer.Viewport.Height, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: one scroll to an estimated end nearer than the height of
	/// the viewport, after which items shown before still show, brings the bottom of the last item to the bottom of the
	/// viewport, though the items measured on the way are taller than the estimate.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Reaches_The_End_At_Once_While_Shown_Items_Stay_In_View()
	{
		// Arrange
		// The window shows the ten short items, so the three tall ones below take their height as the estimate.
		double[] heights = [.. Enumerable.Repeat(30.0, 10), .. Enumerable.Repeat(200.0, 3)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		scrollViewer.ScrollToEnd();

		scrollViewer.UpdateLayout();

		// Assert
		(FindTop(list, scrollViewer, heights.Length - 1) + heights[^1])
			.Should()
			.BeApproximately(scrollViewer.Viewport.Height, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: only the items that the viewport shows get containers.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Realizes_Only_The_Shown_Items()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		// Act
		Show(scrollViewer);

		// Assert
		int[] indexes = [.. list.GetRealizedContainers().Select(list.IndexFromContainer).Order()];

		// The items start at 0, 20, 55, 105, 170, 250, 270 and 305: the eighth one starts below the viewport.
		indexes
			.Should()
			.Equal(0, 1, 2, 3, 4, 5, 6);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: an item that is its own container is refused, as the
	/// panel needs a container for every item.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Refuses_An_Item_That_Is_Its_Own_Container()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		ItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = new Control[]
			{
				new Border()
			}
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		// Act
		Action act = () => Show(scrollViewer);

		// Assert
		act
			.Should()
			.Throw<InvalidOperationException>();
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the spare containers serve the next items, so the panel
	/// builds no new ones.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Reuses_The_Spare_Containers()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// A jump builds the items it shows before the items it leaves go to the pool.
		scrollViewer.Offset = new Vector(0.0, 1500.0);

		scrollViewer.UpdateLayout();

		int count = sut.Children.Count;

		// Act
		scrollViewer.Offset = new Vector(0.0, 3000.0);

		scrollViewer.UpdateLayout();

		// Assert
		sut.Children
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: a scroll by the height of an item, which at a fractional
	/// display scale ends an item at the top up to a rounding error, shows the next one from its start.
	/// </summary>
	[AvaloniaTest]
	public void MeasureOverride_Shows_The_Next_Item_At_The_Top_After_A_Scroll_By_A_Whole_One([Values(1.25, 1.5, 1.75)] double scale)
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Enumerable.Repeat(21.0, ItemCount)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		window.SetRenderScaling(scale);

		window.UpdateLayout();

		// The layout gives an item whole device pixels.
		double height = Math.Ceiling(21.0 * scale) / scale;

		List<string> misses = [];

		// Act
		for (int index = 1; index <= 50; index++)
		{
			scrollViewer.Offset = new Vector(0.0, index * height);

			scrollViewer.UpdateLayout();

			double? top = FindTop(list, scrollViewer, index);

			if (top is null || Math.Abs(top.Value) > 0.5)
			{
				misses.Add($"item {index}: {top}");
			}
		}

		// Assert
		misses
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the item at the top that shrinks stays where it is
	/// while its end is in view, and shows from its start at the top once its end would leave the viewport, as a group
	/// collapsed while the list is scrolled into it.
	/// </summary>
	[AvaloniaTest]
	[TestCase(30.0, -WithinOffset)]
	[TestCase(WithinOffset, 0.0)]
	[TestCase(5.0, 0.0)]
	public void MeasureOverride_Top_Item_That_Shrinks_Stays_In_View(double height, double expectedTop)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(Heights);

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items[TopIndex].Height = height;

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex)
			.Should()
			.BeApproximately(expectedTop, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.MeasureOverride" />: the item at the top that shrinks, at a fractional
	/// display scale, to end at the top edge up to a rounding error shows from its start at the top.
	/// </summary>
	[AvaloniaTest]
	[TestCase(1.25, 20)]
	[TestCase(1.5, 22)]
	[TestCase(1.75, 20)]
	public void MeasureOverride_Top_Item_That_Shrinks_To_The_Top_Edge_Stays_In_View(double scale, int index)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(Heights);

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		window.SetRenderScaling(scale);

		window.UpdateLayout();

		// Eight device pixels of the item are scrolled out of view.
		double hiddenHeight = 8.0 / scale;

		list.ScrollIntoView(index);

		scrollViewer.Offset += new Vector(0.0, FindTop(list, scrollViewer, index)!.Value + hiddenHeight);

		scrollViewer.UpdateLayout();

		// Act
		items[index].Height = hiddenHeight;

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, index)
			.Should()
			.BeApproximately(0.0, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: a cleared list keeps every container in the tree as a
	/// hidden spare.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Clear_Keeps_Every_Container_As_A_Spare()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		int count = sut.Children.Count;

		// Act
		items.Clear();

		scrollViewer.UpdateLayout();

		// Assert
		list.GetRealizedContainers()
			.Should()
			.BeEmpty();

		sut.Children.Where(static x => !x.IsVisible)
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: a section inserted above leaves the item at the top and the
	/// header that goes out over it where they are.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Insert_Above_Keeps_The_Items_Under_The_Header_In_Place()
	{
		// Arrange
		const int headerIndex = SectionItemCount + 1;

		AvaloniaList<SizedItem> items = [.. SizedItemFactory.CreateSizedSections(3, HeaderHeight, SectionHeights)];

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// The last item of the section is lower than the header, which then starts above it.
		ScrollToItem(list, scrollViewer, headerIndex + SectionItemCount);

		SizedItem[] inserted = SizedItemFactory.CreateSizedSections(1, HeaderHeight, 20.0, 20.0);

		// Act
		items.InsertRange(0, inserted);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, headerIndex + SectionItemCount + inserted.Length)
			.Should()
			.Be(-WithinOffset);

		FindTop(list, scrollViewer, headerIndex + inserted.Length)
			.Should()
			.Be(SectionHeights[^1] - WithinOffset - HeaderHeight);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: an item inserted above the top leaves the item at the
	/// top where it is.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Insert_Above_Keeps_The_Top_Item_In_Place()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items.Insert(0, SizedItemFactory.CreateSizedItem(30.0));

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex + 1)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: an item inserted before the shown ones is reported as a
	/// new index of each of their containers.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Insert_Reports_The_New_Index_Of_Each_Container()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		List<ContainerIndexChangedEventArgs> changes = [];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		list.ContainerIndexChanged += (_, e) => changes.Add(e);

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		items.Insert(0, SizedItemFactory.CreateSizedItem(30.0));

		// Assert
		changes.Select(static x => new { x.OldIndex, x.NewIndex }).OrderBy(static x => x.OldIndex).ThenBy(static x => x.NewIndex)
			.Should()
			.Equal(
				new { OldIndex = 0, NewIndex = 1 },
				new { OldIndex = 1, NewIndex = 2 },
				new { OldIndex = 2, NewIndex = 3 },
				new { OldIndex = 3, NewIndex = 4 },
				new { OldIndex = 4, NewIndex = 5 },
				new { OldIndex = 5, NewIndex = 6 },
				new { OldIndex = 6, NewIndex = 7 });
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: an item moved from above the top to below it leaves the
	/// item at the top where it is shown, one index higher.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Move_From_Above_To_Below_Keeps_The_Top_Item_In_Place()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items.Move(0, TopIndex + 3);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex - 1)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: the item at the top moved to the start of the list stays
	/// where it is shown, and the list follows it.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Move_Of_The_Top_Item_Keeps_It_In_Place()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items.Move(TopIndex, 0);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, 0)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: an item removed above the top leaves the item at the top
	/// where it is.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Removal_Above_Keeps_The_Top_Item_In_Place()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items.RemoveAt(0);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex - 1)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: the items below the one at the top move up into its place
	/// when it is removed while the list is scrolled into it by more than the height of the next one.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Removal_Of_A_Tall_Top_Item_Moves_The_Items_Below_Into_Its_Place()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// 30 px into an item of 80 px; the next one is 20 px high and ends 10 px above the top edge in its place.
		ScrollToItem(list, scrollViewer, TopIndex + 1);

		scrollViewer.Offset += new Vector(0.0, 20.0);

		scrollViewer.UpdateLayout();

		// Act
		items.RemoveAt(TopIndex + 1);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex + 2)
			.Should()
			.BeApproximately(-10.0, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: a header whose items fill the whole window stays at the
	/// top when they all go, as an object that is collapsed, and the next header comes right below it.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Removal_Of_The_Items_Under_The_Header_Leaves_It_At_The_Top()
	{
		// Arrange
		const int headerIndex = SectionItemCount + 1;

		AvaloniaList<SizedItem> items = [.. SizedItemFactory.CreateSizedSections(8, HeaderHeight, SectionHeights)];

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		// Act
		items.RemoveRange(headerIndex + 1, SectionItemCount);

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, headerIndex)
			.Should()
			.Be(0.0);

		FindTop(list, scrollViewer, headerIndex + 1)
			.Should()
			.Be(HeaderHeight);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: the item at the top, removed or put back further down at
	/// once as a drop does, gives its place on the screen to the next item.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Removal_Of_The_Top_Item_Puts_The_Next_One_In_Its_Place([Values] bool isPutBackBelow)
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		SizedItem top = items[TopIndex];

		// Act
		items.RemoveAt(TopIndex);

		if (isPutBackBelow)
		{
			items.Insert(TopIndex + 3, top);
		}

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, TopIndex)
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: the view of a removed item leaves the tree, so a popup
	/// open in it closes, and the other views stay with their items.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Removal_Takes_The_View_Out_Of_The_Tree()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(static () => new HeightCachingVirtualizingPanel()),
			ItemsSource = items,
			ItemTemplate = new FuncDataTemplate<SizedItem>(static (_, _) => new Panel
			{
				Children =
				{
					new Popup
					{
						Child = new Border()
					}
				},
				Height = 30.0
			})
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		Control removed = list.ContainerFromIndex(1)!;

		Control kept = list.ContainerFromIndex(2)!;

		Popup popup = removed
			.GetLogicalDescendants()
			.OfType<Popup>()
			.Single();

		popup.Open();

		bool wasOpen = popup.IsOpen;

		// Act
		items.RemoveAt(1);

		scrollViewer.UpdateLayout();

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		popup.IsOpen
			.Should()
			.BeFalse();

		removed.IsAttachedToVisualTree()
			.Should()
			.BeFalse();

		list.ContainerFromIndex(1)
			.Should()
			.BeSameAs(kept);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnItemsChanged" />: a sort done by moves, as the dataset sorts its records,
	/// leaves the item at the top where it is, at its new index.
	/// </summary>
	[AvaloniaTest]
	public void OnItemsChanged_Sort_Keeps_The_Top_Item_In_Place()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Heights)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		ScrollToItem(list, scrollViewer, TopIndex);

		SizedItem top = items[TopIndex];

		SizedItem[] sorted = [.. items.OrderByDescending(static x => x.Height)];

		// Act
		for (int index = 0; index < sorted.Length; index++)
		{
			items.Move(items.IndexOf(sorted[index]), index);
		}

		scrollViewer.UpdateLayout();

		// Assert
		FindTop(list, scrollViewer, items.IndexOf(top))
			.Should()
			.BeApproximately(-WithinOffset, 0.5);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.OnKeyDown" />: a page is as high as the window without the header held at the
	/// top, so no item passes under it unseen.
	/// </summary>
	[AvaloniaTest]
	[TestCase(PhysicalKey.PageDown, 1.0)]
	[TestCase(PhysicalKey.PageUp, -1.0)]
	public void OnKeyDown_Scrolls_By_A_Page_Without_The_Header(PhysicalKey key, double direction)
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(4, EvenHeight, Enumerable.Repeat(EvenHeight, SectionItemCount)),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Window window = Show(scrollViewer);

		scrollViewer.Offset = new Vector(0.0, TopIndex * EvenHeight);

		scrollViewer.UpdateLayout();

		// An item wholly in view, which the focus does not move.
		((ItemViewDecorator)list.ContainerFromIndex(TopIndex + 3)!)
			.Child!
			.Focus();

		// Act
		window.KeyPressQwerty(key, RawInputModifiers.None);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be((TopIndex * EvenHeight) + (direction * (scrollViewer.Viewport.Height - EvenHeight)));
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ScrollIntoView" />: a far item is built and brought into the viewport, and
	/// the lookups of the containers agree on it.
	/// </summary>
	[AvaloniaTest]
	public void ScrollIntoView_Brings_A_Far_Item_Into_View()
	{
		// Arrange
		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(Heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		// Act
		list.ScrollIntoView(80);

		// Assert
		Control container = list.ContainerFromIndex(80)!;

		double top = container.TranslatePoint(default, scrollViewer)!.Value.Y;

		top
			.Should()
			.BeInRange(0.0, scrollViewer.Viewport.Height - container.Bounds.Height);

		list.IndexFromContainer(container)
			.Should()
			.Be(80);

		list.GetRealizedContainers()
			.Should()
			.Contain(container);

		list.ContainerFromIndex(0)
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ScrollIntoView" />: an item above the viewport comes to its top edge, though the
	/// heights measured on the way move the item down into the viewport or below it.
	/// </summary>
	[AvaloniaTest]
	public void ScrollIntoView_Shows_An_Item_Above_At_The_Top_Edge([Values(460, 480)] int index)
	{
		// Arrange
		// The list takes 20 px for an item until it measures the higher ones, which the scroll into view meets first: the new
		// average moves the items there by about 900 px.
		double[] heights = [.. Enumerable.Repeat(20.0, index), .. Enumerable.Repeat(30.0, 20), .. Enumerable.Repeat(20.0, 500)];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedItems(heights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.Offset = new Vector(0.0, 10000.0);

		scrollViewer.UpdateLayout();

		// Act
		list.ScrollIntoView(index);

		// Assert
		FindTop(list, scrollViewer, index)
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ScrollIntoView" />: an item above the viewport comes right under the header
	/// held at the top, though neither the header nor the item between them is measured yet.
	/// </summary>
	[AvaloniaTest]
	public void ScrollIntoView_Shows_An_Item_Above_Right_Under_The_Header()
	{
		// Arrange
		const int headerIndex = SectionItemCount + 1;

		HeightCachingVirtualizingPanel sut = new()
		{
			StickyHeaderType = typeof(SizedHeader)
		};

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = SizedItemFactory.CreateSizedSections(8, HeaderHeight, SectionHeights),
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		scrollViewer.ScrollToEnd();

		scrollViewer.UpdateLayout();

		// Act
		list.ScrollIntoView(headerIndex + 2);

		// Assert
		FindTop(list, scrollViewer, headerIndex + 2)
			.Should()
			.Be(HeaderHeight);

		FindTop(list, scrollViewer, headerIndex)
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="HeightCachingVirtualizingPanel.ScrollIntoView" />: an item just added in view needs no scroll, and the next
	/// jump then builds no items between it and the place it comes to, of which there may be thousands.
	/// </summary>
	[AvaloniaTest]
	public void ScrollIntoView_Without_A_Scroll_Leaves_The_Next_Jump_Alone()
	{
		// Arrange
		ObservableCollection<SizedItem> items = [.. SizedItemFactory.CreateSizedItems(Enumerable.Repeat(EvenHeight, 1000))];

		HeightCachingVirtualizingPanel sut = new();

		TypeRecyclingItemsControl list = new()
		{
			ItemsPanel = new FuncTemplate<Panel?>(() => sut),
			ItemsSource = items,
			ItemTemplate = SizedItemFactory.CreateSizedItemTemplate()
		};

		ScrollViewer scrollViewer = new()
		{
			Content = list
		};

		Show(scrollViewer);

		int count = list
			.GetRealizedContainers()
			.Count();

		items.Insert(2, SizedItemFactory.CreateSizedItem(EvenHeight));

		list.ScrollIntoView(2);

		// Act
		scrollViewer.Offset = new Vector(0.0, 900 * EvenHeight);

		scrollViewer.UpdateLayout();

		// Assert
		// The shown items before and after the act, each with one more at an edge, and the added one.
		sut.Children.Count
			.Should()
			.BeLessThanOrEqualTo((2 * count) + 3);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the distance from the top of <paramref name="scrollViewer" /> to the top edge of each shown item at its own
	/// place, by the index of the item.
	/// </summary>
	private static Dictionary<int, double> FindOwnTops(ItemsControl list, ScrollViewer scrollViewer)
	{
		return list
			.GetRealizedContainers()
			.Where(static x => !x.Classes.Contains(":sticky"))
			.ToDictionary(list.IndexFromContainer, x => x.TranslatePoint(default, scrollViewer)!.Value.Y);
	}

	/// <summary>
	/// Distance from the top of <paramref name="scrollViewer" /> to the top edge of the item at <paramref name="index" />;
	/// <c>null</c> while no container is built for it.
	/// </summary>
	private static double? FindTop(
		ItemsControl list,
		ScrollViewer scrollViewer,
		int index)
	{
		return list
			.ContainerFromIndex(index)?
			.TranslatePoint(default, scrollViewer)?
			.Y;
	}

	/// <summary>
	/// Returns the item shown at the top edge of <paramref name="scrollViewer" /> and the distance to its top edge.
	/// </summary>
	private static TopItem FindTopItem(ItemsControl list, ScrollViewer scrollViewer)
	{
		foreach (Control container in list.GetRealizedContainers())
		{
			double top = container.TranslatePoint(default, scrollViewer)!.Value.Y;

			if (top <= 0.0 && top + container.Bounds.Height > 0.0)
			{
				return new(list.IndexFromContainer(container), top);
			}
		}

		throw new InvalidOperationException();
	}

	/// <summary>
	/// Scrolls the list so that the item at <paramref name="index" /> comes to the top, <see cref="WithinOffset" /> into it.
	/// </summary>
	private static void ScrollToItem(
		ItemsControl list,
		ScrollViewer scrollViewer,
		int index)
	{
		list.ScrollIntoView(index);

		double top = FindTop(list, scrollViewer, index) ?? throw new InvalidOperationException();

		scrollViewer.Offset += new Vector(0.0, top + WithinOffset);

		scrollViewer.UpdateLayout();
	}

	/// <summary>
	/// Shows <paramref name="scrollViewer" /> in a window too short to hold all the items.
	/// </summary>
	private static Window Show(ScrollViewer scrollViewer)
	{
		return HeadlessWindow.Show(
			scrollViewer,
			width: WindowWidth,
			height: WindowHeight);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// The item shown at the top edge of a scroll viewer.
	/// </summary>
	/// <param name="Index">Index of the item.</param>
	/// <param name="Top">Top edge of the item relative to the top edge of the viewer.</param>
	private sealed record TopItem(int Index, double Top);
	#endregion
}
