using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Factories;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="RealizedItems" /> type.
/// </summary>
[TestFixture]
internal sealed class RealizedItemsTests
{
	#region Methods
	/// <summary>
	/// <see cref="RealizedItems.GetContainer" />: an index whose item has no container gives none.
	/// </summary>
	[AvaloniaTest]
	public void GetContainer_Finds_Nothing_For_An_Index_Without_A_Container()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0);

		RealizedItems sut = new();

		sut.Add(new Border(), 0, items[0]);

		// Act
		Control? container = sut.GetContainer(1);

		// Assert
		container
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="RealizedItems.GetContainer" />: an index gives the container built for its item.
	/// </summary>
	[AvaloniaTest]
	public void GetContainer_Finds_The_Container_Of_An_Index()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0);

		Border first = new();

		Border second = new();

		RealizedItems sut = new();

		sut.Add(first, 0, items[0]);

		sut.Add(second, 1, items[1]);

		// Act
		Control? container = sut.GetContainer(1);

		// Assert
		container
			.Should()
			.BeSameAs(second);
	}

	/// <summary>
	/// <see cref="RealizedItems.GetIndex" />: a container that is not built for an item has no index.
	/// </summary>
	[AvaloniaTest]
	public void GetIndex_Finds_Nothing_For_An_Unknown_Container()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0);

		RealizedItems sut = new();

		sut.Add(new Border(), 0, items[0]);

		// Act
		int index = sut.GetIndex(new Border());

		// Assert
		index
			.Should()
			.Be(-1);
	}

	/// <summary>
	/// <see cref="RealizedItems.GetIndex" />: a container gives the index of its item.
	/// </summary>
	[AvaloniaTest]
	public void GetIndex_Finds_The_Index_Of_A_Container()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0);

		Border second = new();

		RealizedItems sut = new();

		sut.Add(new Border(), 0, items[0]);

		sut.Add(second, 1, items[1]);

		// Act
		int index = sut.GetIndex(second);

		// Assert
		index
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="RealizedItems.IsRemoved" />: a container keeps an item that only moves.
	/// </summary>
	[AvaloniaTest]
	public void IsRemoved_Is_False_For_A_Moved_Item()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0);

		Border container = new();

		RealizedItems sut = new();

		sut.Add(container, 1, items[1]);

		// Act
		bool isRemoved = sut.IsRemoved(container, new NotifyCollectionChangedEventArgs(
			NotifyCollectionChangedAction.Move,
			items[1],
			0,
			1));

		// Assert
		isRemoved
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="RealizedItems.IsRemoved" />: a container that is not built for an item loses none.
	/// </summary>
	[AvaloniaTest]
	public void IsRemoved_Is_False_For_An_Unknown_Container()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0);

		RealizedItems sut = new();

		sut.Add(new Border(), 0, items[0]);

		// Act
		bool isRemoved = sut.IsRemoved(new Border(), new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, items[0], 0));

		// Assert
		isRemoved
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="RealizedItems.IsRemoved" />: a container loses its item by a removal of that item, not of a neighbour.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0, false)]
	[TestCase(1, true)]
	[TestCase(2, false)]
	public void IsRemoved_Tells_A_Removal_Of_The_Item(int index, bool expected)
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		Border container = new();

		RealizedItems sut = new();

		sut.Add(container, 1, items[1]);

		// Act
		bool isRemoved = sut.IsRemoved(container, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, items[index], index));

		// Assert
		isRemoved
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="RealizedItems.Remove" />: a removed container is found neither by itself nor by its index.
	/// </summary>
	[AvaloniaTest]
	public void Remove_Forgets_The_Container()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0);

		Border container = new();

		RealizedItems sut = new();

		sut.Add(container, 0, items[0]);

		// Act
		sut.Remove(container);

		// Assert
		sut.GetIndex(container)
			.Should()
			.Be(-1);

		sut.GetContainer(0)
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="RealizedItems.Renumber" />: the containers take the indexes of their items in the new order.
	/// </summary>
	[AvaloniaTest]
	public void Renumber_After_A_Move_Follows_The_Items()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		Border first = new();

		Border second = new();

		Border third = new();

		List<ContainerIndexChangedEventArgs> changes = [];

		RealizedItems sut = new();

		sut.Add(first, 0, items[0]);

		sut.Add(second, 1, items[1]);

		sut.Add(third, 2, items[2]);

		// Act
		IReadOnlyList<Control> gone = sut.Renumber(
			[items[2], items[0], items[1]],
			new(
				NotifyCollectionChangedAction.Move,
				items[2],
				0,
				2),
			(container, oldIndex, newIndex) => changes.Add(new(
				container,
				oldIndex,
				newIndex)));

		// Assert
		changes.Select(static x => x.Container)
			.Should()
			.Equal(first, second, third);

		changes.Select(static x => x.OldIndex)
			.Should()
			.Equal(0, 1, 2);

		changes.Select(static x => x.NewIndex)
			.Should()
			.Equal(1, 2, 0);

		gone
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="RealizedItems.Renumber" />: the container of a removed item is forgotten and returned, and the containers
	/// below it move up.
	/// </summary>
	[AvaloniaTest]
	public void Renumber_After_A_Removal_Takes_Out_The_Container_Of_The_Item()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0);

		Border second = new();

		Border third = new();

		List<ContainerIndexChangedEventArgs> changes = [];

		RealizedItems sut = new();

		sut.Add(new Border(), 0, items[0]);

		sut.Add(second, 1, items[1]);

		sut.Add(third, 2, items[2]);

		// Act
		IReadOnlyList<Control> gone = sut.Renumber(
			// Not looked into: a pass over a long list at each of its many events would take seconds.
			[],
			new(
				NotifyCollectionChangedAction.Remove,
				items[1],
				1),
			(container, oldIndex, newIndex) => changes.Add(new(
				container,
				oldIndex,
				newIndex)));

		// Assert
		gone
			.Should()
			.Equal(second);

		changes.Select(static x => x.Container)
			.Should()
			.Equal(third);

		changes.Select(static x => x.OldIndex)
			.Should()
			.Equal(2);

		changes.Select(static x => x.NewIndex)
			.Should()
			.Equal(1);

		sut.GetIndex(second)
			.Should()
			.Be(-1);
	}

	/// <summary>
	/// <see cref="RealizedItems.Renumber" />: after a reset the containers of the items still in the list are renumbered,
	/// the others are forgotten and returned.
	/// </summary>
	[AvaloniaTest]
	public void Renumber_After_A_Reset_Keeps_The_Items_Still_In_The_List()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0, 40.0);

		Border first = new();

		Border second = new();

		Border third = new();

		List<ContainerIndexChangedEventArgs> changes = [];

		RealizedItems sut = new();

		sut.Add(first, 0, items[0]);

		sut.Add(second, 1, items[1]);

		sut.Add(third, 2, items[2]);

		// Act
		IReadOnlyList<Control> gone = sut.Renumber(
			[items[1], items[3]],
			new(NotifyCollectionChangedAction.Reset),
			(container, oldIndex, newIndex) => changes.Add(new(
				container,
				oldIndex,
				newIndex)));

		// Assert
		gone
			.Should()
			.Equal(first, third);

		changes.Select(static x => x.Container)
			.Should()
			.Equal(second);

		changes.Select(static x => x.OldIndex)
			.Should()
			.Equal(1);

		changes.Select(static x => x.NewIndex)
			.Should()
			.Equal(0);
	}

	/// <summary>
	/// <see cref="RealizedItems.Renumber" />: an item inserted above moves the containers below it down, and the containers
	/// above it keep their indexes.
	/// </summary>
	[AvaloniaTest]
	public void Renumber_After_An_Insert_Moves_The_Containers_Below()
	{
		// Arrange
		SizedItem[] items = SizedItemFactory.CreateSizedItems(10.0, 20.0, 30.0, 40.0);

		Border second = new();

		Border third = new();

		List<ContainerIndexChangedEventArgs> changes = [];

		RealizedItems sut = new();

		sut.Add(new Border(), 0, items[0]);

		sut.Add(second, 1, items[1]);

		sut.Add(third, 2, items[2]);

		// Act
		IReadOnlyList<Control> gone = sut.Renumber(
			// Not looked into: a pass over a long list at each of its many events would take seconds.
			[],
			new(
				NotifyCollectionChangedAction.Add,
				items[3],
				1),
			(container, oldIndex, newIndex) => changes.Add(new(
				container,
				oldIndex,
				newIndex)));

		// Assert
		changes.Select(static x => x.Container)
			.Should()
			.Equal(second, third);

		changes.Select(static x => x.OldIndex)
			.Should()
			.Equal(1, 2);

		changes.Select(static x => x.NewIndex)
			.Should()
			.Equal(2, 3);

		gone
			.Should()
			.BeEmpty();
	}
	#endregion
}
