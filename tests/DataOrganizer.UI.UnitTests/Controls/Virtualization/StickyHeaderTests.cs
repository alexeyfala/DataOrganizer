using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;
using System.Collections.Specialized;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="StickyHeader" /> type.
/// </summary>
[TestFixture]
internal sealed class StickyHeaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="StickyHeader.FindIndex" />: the header of an item is the nearest one above it, a header is its own, and the
	/// items above the first header have none.
	/// </summary>
	[Test]
	[TestCase(0, -1)]
	[TestCase(1, 1)]
	[TestCase(3, 1)]
	[TestCase(4, 4)]
	[TestCase(5, 4)]
	public void FindIndex_Finds_The_Nearest_Header_Above(int index, int expected)
	{
		// Arrange
		SizedItem[] items =
		[
			SizedItemFactory.CreateSizedItem(),
			.. SizedItemFactory.CreateSizedSections(1, 24.0, 20.0, 20.0),
			.. SizedItemFactory.CreateSizedSections(1, 24.0, 20.0)
		];

		StickyHeader sut = new(new ItemHeights(), new RealizedItems())
		{
			ItemType = typeof(SizedHeader)
		};

		// Act
		int header = sut.FindIndex(items, index);

		// Assert
		header
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="StickyHeader.FindUncovered" />: a removal of the item right under the header gives the header and its place, a
	/// removal further down nothing.
	/// </summary>
	[AvaloniaTest]
	[TestCase(1, 2, true)]
	[TestCase(3, 1, false)]
	public void FindUncovered_Gives_The_Header_Once_The_Item_Under_It_Goes(
		int start,
		int count,
		bool isUncovered)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedSections(1, 24.0, 20.0, 20.0, 20.0);

		RealizedItems realized = new();

		Border header = new();

		Border covered = new();

		realized.Add(header, 0, items[0]);

		realized.Add(covered, 2, items[2]);

		StickyHeader sut = new(new ItemHeights(), realized);

		header.Arrange(new Rect(0.0, 30.0, 100.0, 24.0));

		sut.Stick(header, covered);

		// Act
		HeldContainer? uncovered = sut.FindUncovered(new NotifyCollectionChangedEventArgs(
			NotifyCollectionChangedAction.Remove,
			items[start..(start + count)],
			start));

		// Assert
		uncovered
			.Should()
			.Be(isUncovered ? new HeldContainer(header, 30.0) : null);
	}

	/// <summary>
	/// <see cref="StickyHeader.GetTop" />: a header without items of its own stays at its place, as the next header is right
	/// below it.
	/// </summary>
	[Test]
	public void GetTop_Leaves_A_Header_Without_Items_At_Its_Place()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedSections(2, 24.0);

		ItemHeights heights = new();

		foreach (SizedItem item in items)
		{
			heights.SetHeight(item, item.Height);
		}

		StickyHeader sut = new(heights, new RealizedItems())
		{
			ItemType = typeof(SizedHeader)
		};

		// Act
		double top = sut.GetTop(items, 0, 10.0);

		// Assert
		top
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="StickyHeader.GetTop" />: a header is at its own place while that is in view, then at the top edge, and goes
	/// out above it as the next header comes.
	/// </summary>
	[Test]
	[TestCase(60.0, 84.0)]
	[TestCase(84.0, 84.0)]
	[TestCase(100.0, 100.0)]
	[TestCase(144.0, 144.0)]
	[TestCase(154.0, 144.0)]
	public void GetTop_Puts_The_Header_At_The_Top_Edge_Until_The_Next_One(double viewportTop, double expected)
	{
		// Arrange
		// The headers start at 0, 84 and 168.
		SizedItem[] items = SizedItemFactory.CreateSizedSections(3, 24.0, 20.0, 20.0, 20.0);

		ItemHeights heights = new();

		foreach (SizedItem item in items)
		{
			heights.SetHeight(item, item.Height);
		}

		StickyHeader sut = new(heights, new RealizedItems())
		{
			ItemType = typeof(SizedHeader)
		};

		// Act
		double top = sut.GetTop(items, 4, viewportTop);

		// Assert
		top
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="StickyHeader.HeadsItems" />: a header heads the items below it, unless the next one is a header or there is
	/// none.
	/// </summary>
	[Test]
	[TestCase(0, true)]
	[TestCase(1, false)]
	[TestCase(2, false)]
	[TestCase(3, false)]
	public void HeadsItems_Tells_A_Header_With_Items_Of_Its_Own(int index, bool expected)
	{
		// Arrange
		SizedItem[] items =
		[
			.. SizedItemFactory.CreateSizedSections(1, 24.0, 20.0),
			.. SizedItemFactory.CreateSizedSections(2, 24.0)
		];

		StickyHeader sut = new(new ItemHeights(), new RealizedItems())
		{
			ItemType = typeof(SizedHeader)
		};

		// Act
		bool headsItems = sut.HeadsItems(items, index);

		// Assert
		headsItems
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="StickyHeader.Release" />: a container that leaves the item under the header is not taken for it once it
	/// serves another item.
	/// </summary>
	[AvaloniaTest]
	public void Release_Forgets_The_Container_Under_The_Header()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedSections(1, 24.0, 20.0, 20.0);

		RealizedItems realized = new();

		Border header = new();

		Border covered = new();

		realized.Add(header, 0, items[0]);

		realized.Add(covered, 1, items[1]);

		StickyHeader sut = new(new ItemHeights(), realized);

		sut.Stick(header, covered);

		// Act
		sut.Release(covered);

		realized.Remove(covered);

		realized.Add(covered, 2, items[2]);

		// Assert
		sut.FindUncovered(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, items[2], 2))
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="StickyHeader.Release" />: the container of the header loses the mark and its place over the others as it
	/// leaves the item.
	/// </summary>
	[AvaloniaTest]
	public void Release_Takes_The_Mark_Off_The_Header()
	{
		// Arrange
		Border header = new();

		StickyHeader sut = new(new ItemHeights(), new RealizedItems());

		sut.Stick(header, new Border());

		// Act
		sut.Release(header);

		// Assert
		header.Classes
			.Should()
			.NotContain(":sticky");

		header.ZIndex
			.Should()
			.Be(0);
	}
	#endregion
}
