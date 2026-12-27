using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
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
	/// Number of the items in the list.
	/// </summary>
	private const int ItemCount = 100;

	/// <summary>
	/// Distance by which a step of a scroll moves the list.
	/// </summary>
	private const double ScrollStep = 30.0;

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
	#endregion

	#region Methods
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
	#endregion

	#region Helpers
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
