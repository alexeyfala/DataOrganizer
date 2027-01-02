using AwesomeAssertions;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="ItemHeights" /> type.
/// </summary>
[TestFixture]
internal sealed class ItemHeightsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ItemHeights.ApplyChange" />: a moved item keeps its height, and the items take their starts in the new
	/// order.
	/// </summary>
	[Test]
	public void ApplyChange_After_A_Move_Keeps_The_Heights_With_Their_Items()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// The starts of the old order are worked out before the move.
		_ = sut.GetStart(items, 1);

		IReadOnlyList<object?> moved = [items[2], items[0], items[1]];

		// Act
		sut.ApplyChange(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, items[2], 0, 2));

		// Assert
		double[] starts = [.. Enumerable.Range(0, moved.Count).Select(x => sut.GetStart(moved, x))];

		starts
			.Should()
			.Equal(0.0, 30.0, 40.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.ApplyChange" />: a removed item leaves the average, and is not measured if it comes back.
	/// </summary>
	[Test]
	public void ApplyChange_After_A_Removal_Forgets_The_Height_Of_The_Item()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// Act
		sut.ApplyChange(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, items[0], 0));

		// Assert
		sut.GetStart(items, 1)
			.Should()
			.Be(25.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.ApplyChange" />: a replaced item leaves the average, and is not measured if it comes back.
	/// </summary>
	[Test]
	public void ApplyChange_After_A_Replace_Forgets_The_Height_Of_The_Old_Item()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		SizedItem replacement = SizedItemFactory.CreateSizedItem();

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// Act
		sut.ApplyChange(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, replacement, items[0], 0));

		// Assert
		sut.GetStart(items, 1)
			.Should()
			.Be(25.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.ApplyChange" />: after a reset no item is measured, so the items are spaced evenly again.
	/// </summary>
	[Test]
	public void ApplyChange_After_A_Reset_Forgets_Every_Height()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// Act
		sut.ApplyChange(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

		// Assert
		double step = sut.GetStart(items, 1);

		sut.GetStart(items, 2)
			.Should()
			.Be(step * 2.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.ApplyChange" />: an item inserted into the list takes the average height, and the items
	/// below it move down by that height.
	/// </summary>
	[Test]
	public void ApplyChange_After_An_Insert_Moves_The_Items_Below()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		SizedItem inserted = SizedItemFactory.CreateSizedItem();

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		IReadOnlyList<object?> changed = [items[0], inserted, items[1], items[2]];

		// Act
		sut.ApplyChange(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, inserted, 1));

		// Assert
		double[] starts = [.. Enumerable.Range(0, changed.Count).Select(x => sut.GetStart(changed, x))];

		starts
			.Should()
			.Equal(0.0, 10.0, 30.0, 50.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.GetExtent" />: the list is as high as its items, an unmeasured one taking the average.
	/// </summary>
	[Test]
	public void GetExtent_Sums_The_Heights_Of_All_Items()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		sut.SetHeight(items[0], items[0].Height);

		sut.SetHeight(items[2], items[2].Height);

		// Act
		double extent = sut.GetExtent(items);

		// Assert
		extent
			.Should()
			.Be(60.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.GetHeight" />: a measured item has its own height, another one the average of the measured ones.
	/// </summary>
	[Test]
	[TestCase(1, 20.0)]
	[TestCase(2, 15.0)]
	public void GetHeight_Gives_The_Measured_Height_Or_The_Average(int index, double expected)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		sut.SetHeight(items[0], items[0].Height);

		sut.SetHeight(items[1], items[1].Height);

		// Act
		double height = sut.GetHeight(items, index);

		// Assert
		height
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ItemHeights.GetStart" />: before any item is measured, every item takes the same height.
	/// </summary>
	[Test]
	public void GetStart_Before_Any_Measure_Spaces_The_Items_Evenly()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		// Act
		double step = sut.GetStart(items, 1);

		double last = sut.GetStart(items, 2);

		// Assert
		step
			.Should()
			.BePositive();

		last
			.Should()
			.Be(step * 2.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.GetStart" />: an item that is not measured takes the average of the measured heights.
	/// </summary>
	[Test]
	public void GetStart_Gives_An_Unmeasured_Item_The_Average_Of_The_Measured_Ones()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(100.0, 20.0, 40.0);

		ItemHeights sut = new();

		sut.SetHeight(items[1], items[1].Height);

		sut.SetHeight(items[2], items[2].Height);

		// Act
		// The first item is the unmeasured one, so the second starts where its height ends.
		double height = sut.GetStart(items, 1);

		// Assert
		height
			.Should()
			.Be(30.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.GetStart" />: the average that an unmeasured item takes is rounded to whole device pixels.
	/// </summary>
	[TestCase(1.0, 21.0)]
	[TestCase(2.0, 20.5)]
	public void GetStart_Rounds_The_Average_To_Whole_Pixels(double layoutScale, double measuredHeight)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(100.0, 20.0, measuredHeight);

		ItemHeights sut = new()
		{
			LayoutScale = layoutScale
		};

		sut.SetHeight(items[1], items[1].Height);

		sut.SetHeight(items[2], items[2].Height);

		// Act
		// The first item is the unmeasured one, so the second starts where its height ends.
		double height = sut.GetStart(items, 1);

		// Assert
		// The average lies half way between two pixels: either of them will do.
		height
			.Should()
			.BeOneOf(20.0, measuredHeight);
	}

	/// <summary>
	/// <see cref="ItemHeights.GetStart" />: an item starts where the heights of the items above it end.
	/// </summary>
	[Test]
	public void GetStart_Sums_The_Heights_Above_The_Item()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// Act
		double[] starts = [.. Enumerable.Range(0, items.Length).Select(x => sut.GetStart(items, x))];

		// Assert
		starts
			.Should()
			.Equal(0.0, 10.0, 30.0);
	}

	/// <summary>
	/// <see cref="ItemHeights.IndexAt" />: an empty list has no item at any offset.
	/// </summary>
	[Test]
	public void IndexAt_Finds_Nothing_In_An_Empty_List()
	{
		// Arrange
		ItemHeights sut = new();

		// Act
		int index = sut.IndexAt([], 0.0);

		// Assert
		index
			.Should()
			.Be(-1);
	}

	/// <summary>
	/// <see cref="ItemHeights.IndexAt" />: the item at an offset is the one whose span holds it, from its start up to the
	/// start of the next one.
	/// </summary>
	[TestCase(0.0, 0)]
	[TestCase(9.5, 0)]
	[TestCase(10.0, 1)]
	[TestCase(29.5, 1)]
	[TestCase(30.0, 2)]
	[TestCase(59.5, 2)]
	public void IndexAt_Finds_The_Item_At_The_Offset(double offset, int expected)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// Act
		int index = sut.IndexAt(items, offset);

		// Assert
		index
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ItemHeights.IndexAt" />: an offset above the list gives the first item, one below it the last.
	/// </summary>
	[TestCase(-5.0, 0)]
	[TestCase(60.0, 2)]
	[TestCase(100.0, 2)]
	public void IndexAt_Takes_The_Edge_Item_For_An_Offset_Outside_The_List(double offset, int expected)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// Act
		int index = sut.IndexAt(items, offset);

		// Assert
		index
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ItemHeights.LayoutScale" />: a new scale rounds the average again, and the items below an unmeasured item
	/// move to their new starts.
	/// </summary>
	[Test]
	public void LayoutScale_Change_Moves_The_Items_Below_An_Unmeasured_One()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(20.0, 21.0, 100.0, 100.0);

		ItemHeights sut = new();

		sut.SetHeight(items[0], items[0].Height);

		sut.SetHeight(items[1], items[1].Height);

		// The starts are worked out before the change, with the average of 20.5 rounded to a whole unit.
		_ = sut.GetStart(items, 3);

		// Act
		sut.LayoutScale = 2.0;

		// Assert
		sut.GetStart(items, 3)
			.Should()
			.Be(61.5);
	}

	/// <summary>
	/// <see cref="ItemHeights.SetHeight" />: a new height of an item moves the items below it.
	/// </summary>
	[Test]
	public void SetHeight_Moves_The_Items_Below()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		ItemHeights sut = new();

		foreach (SizedItem item in items)
		{
			sut.SetHeight(item, item.Height);
		}

		// The starts of the old heights are worked out before the change.
		_ = sut.GetStart(items, 2);

		// Act
		sut.SetHeight(items[0], 50.0);

		// Assert
		sut.GetStart(items, 2)
			.Should()
			.Be(70.0);
	}
	#endregion
}
