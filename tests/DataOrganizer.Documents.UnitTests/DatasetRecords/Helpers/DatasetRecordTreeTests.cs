using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Enums;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.TestSupport.Common;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace DataOrganizer.Documents.UnitTests.DatasetRecords.Helpers;

/// <summary>
/// Tests of <see cref="DatasetRecordTree" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetRecordTreeTests
{
	#region Methods
	/// <summary>
	/// <see cref="DatasetRecordTree.Add" />: a record added to a collapsed group opens the group.
	/// </summary>
	[Test]
	public void Add_Expands_The_Group()
	{
		// Arrange
		RecordsGroup group = new()
		{
			IsExpanded = false
		};

		ObservableCollection<DatasetRecordBase> records = [group];

		// Act
		DatasetRecordTree.Add(records, new ValueRecord(), group);

		// Assert
		group.IsExpanded
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Add" />: a new record goes after the records already there, in a group or at the root.
	/// </summary>
	[Test]
	public void Add_Puts_The_Record_Last([Values] bool toGroup)
	{
		// Arrange
		ValueRecord added = new();

		RecordsGroup group = new()
		{
			Children = [new ValueRecord(), new KeyValueRecord()]
		};

		ObservableCollection<DatasetRecordBase> records = [new ValueRecord(), group];

		// Whichever collection gets the record, the rest of the test reads the same.
		ObservableCollection<DatasetRecordBase> target = toGroup
			? group.Children
			: records;

		// Act
		DatasetRecordTree.Add(records, added, toGroup ? group : null);

		// Assert
		target
			.Should()
			.HaveCount(3);

		target[^1]
			.Should()
			.BeSameAs(added);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.ApplyOrders" />: an order that loses a record leaves every collection as it was, also
	/// those whose own order comes earlier in the plan and is sound.
	/// </summary>
	[Test]
	public void ApplyOrders_Changes_Nothing_When_An_Order_Loses_A_Record()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		ValueRecord fourth = new();

		ObservableCollection<DatasetRecordBase> sound = [first, second];

		ObservableCollection<DatasetRecordBase> faulty = [third, fourth];

		// Act
		bool result = DatasetRecordTree.ApplyOrders([new(sound, [second, first]), new(faulty, [fourth])]);

		// Assert
		result
			.Should()
			.BeFalse();

		sound
			.Should()
			.Equal(first, second);

		faulty
			.Should()
			.Equal(third, fourth);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.ApplyOrders" />: a collection holds all its records at every change on the way to its
	/// new order, so a failure in the middle loses none of them.
	/// </summary>
	[Test]
	public void ApplyOrders_Keeps_Every_Record_In_The_Collection_While_It_Reorders()
	{
		// Arrange
		ValueRecord first = new()
		{
			Value = "a"
		};

		ValueRecord second = new()
		{
			Value = "b"
		};

		ValueRecord third = new()
		{
			Value = "c"
		};

		ValueRecord fourth = new()
		{
			Value = "d"
		};

		ObservableCollection<DatasetRecordBase> records = [first, second, third, fourth];

		List<string?[]> shown = [];

		records.CollectionChanged += (_, _) => shown.Add([.. records.OfType<ValueRecord>().Select(static x => x.Value)]);

		// Act
		bool result = DatasetRecordTree.ApplyOrders([new(records, [fourth, third, second, first])]);

		// Assert
		result
			.Should()
			.BeTrue();

		records
			.Should()
			.Equal(fourth, third, second, first);

		shown
			.Should()
			.NotBeEmpty()
			.And
			.AllSatisfy(static x => x.Should().BeEquivalentTo("a", "b", "c", "d"));
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.ApplyOrders" />: a record already at its place in the new order is not moved, so the list
	/// keeps its element.
	/// </summary>
	[Test]
	public void ApplyOrders_Leaves_The_Records_At_Their_Place_Unmoved()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		ObservableCollection<DatasetRecordBase> records = [first, second, third];

		List<NotifyCollectionChangedEventArgs> moves = [];

		records.CollectionChanged += (_, e) => moves.Add(e);

		// Act
		bool result = DatasetRecordTree.ApplyOrders([new(records, [first, third, second])]);

		// Assert
		result
			.Should()
			.BeTrue();

		moves.Select(static x => new { x.OldStartingIndex, x.NewStartingIndex })
			.Should()
			.Equal(new { OldStartingIndex = 2, NewStartingIndex = 1 });
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Delete" />: a record deep in the groups leaves its own group, and the other records
	/// stay.
	/// </summary>
	[Test]
	public void Delete_Removes_A_Record_Of_A_Nested_Group()
	{
		// Arrange
		ValueRecord kept = new();

		ValueRecord deleted = new();

		RecordsGroup inner = new()
		{
			Children = [kept, deleted]
		};

		RecordsGroup outer = new()
		{
			Children = [inner]
		};

		ValueRecord sibling = new();

		ObservableCollection<DatasetRecordBase> records = [outer, sibling];

		// Act
		DatasetRecordTree.Delete(records, deleted);

		// Assert
		inner.Children
			.Should()
			.Equal(kept);

		outer.Children
			.Should()
			.Equal(inner);

		records
			.Should()
			.Equal(outer, sibling);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Delete" />: a record at the root leaves the root, and the groups keep their records.
	/// </summary>
	[Test]
	public void Delete_Removes_A_Top_Level_Record()
	{
		// Arrange
		ValueRecord deleted = new();

		ValueRecord child = new();

		RecordsGroup group = new()
		{
			Children = [child]
		};

		ObservableCollection<DatasetRecordBase> records = [deleted, group];

		// Act
		DatasetRecordTree.Delete(records, deleted);

		// Assert
		records
			.Should()
			.Equal(group);

		group.Children
			.Should()
			.Equal(child);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.ExpandGroupsAround" />: the groups around a group open at every depth, while the group itself
	/// and the groups beside it stay collapsed; asked again, nothing is left to open.
	/// </summary>
	[Test]
	public void ExpandGroupsAround_Opens_Only_The_Groups_Around_The_Record()
	{
		// Arrange
		RecordsGroup found = CreateCollapsedGroup(new ValueRecord());

		RecordsGroup inner = CreateCollapsedGroup(found);

		RecordsGroup beside = CreateCollapsedGroup(new ValueRecord());

		RecordsGroup outer = CreateCollapsedGroup(beside, inner);

		DatasetRecordBase[] records = [outer];

		// Act
		bool isExpanded = DatasetRecordTree.ExpandGroupsAround(records, found);

		bool isExpandedAgain = DatasetRecordTree.ExpandGroupsAround(records, found);

		// Assert
		isExpanded
			.Should()
			.BeTrue();

		isExpandedAgain
			.Should()
			.BeFalse();

		outer.IsExpanded
			.Should()
			.BeTrue();

		inner.IsExpanded
			.Should()
			.BeTrue();

		found.IsExpanded
			.Should()
			.BeFalse();

		beside.IsExpanded
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FindOwner" />: returns the owning children collection for a deeply nested record.
	/// </summary>
	[Test]
	public void FindOwner_Returns_Children_For_Nested_Record()
	{
		// Arrange
		ValueRecord deep = new() { Value = "deep" };

		RecordsGroup inner = new() { Name = "inner" };

		inner
			.Children
			.Add(deep);

		RecordsGroup outer = new() { Name = "outer" };

		outer
			.Children
			.Add(inner);

		ObservableCollection<DatasetRecordBase> root = [outer];

		// Act
		ObservableCollection<DatasetRecordBase>? owner = DatasetRecordTree.FindOwner(root, deep);

		// Assert
		owner
			.Should()
			.BeSameAs(inner.Children);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FindOwner" />: returns <c>null</c> when the record is not present anywhere.
	/// </summary>
	[Test]
	public void FindOwner_Returns_Null_When_Absent()
	{
		// Arrange
		ObservableCollection<DatasetRecordBase> root = [new ValueRecord { Value = "A" }];

		ValueRecord stranger = new() { Value = "stranger" };

		// Act
		ObservableCollection<DatasetRecordBase>? owner = DatasetRecordTree.FindOwner(root, stranger);

		// Assert
		owner
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FindOwner" />: returns the root collection for a top-level record.
	/// </summary>
	[Test]
	public void FindOwner_Returns_Root_For_Top_Level_Record()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ObservableCollection<DatasetRecordBase> root = [a];

		// Act
		ObservableCollection<DatasetRecordBase>? owner = DatasetRecordTree.FindOwner(root, a);

		// Assert
		owner
			.Should()
			.BeSameAs(root);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FindTopRecord" />: returns <c>null</c> when the record is not present anywhere.
	/// </summary>
	[Test]
	public void FindTopRecord_Returns_Null_When_Absent()
	{
		// Arrange
		ObservableCollection<DatasetRecordBase> records =
		[
			new ValueRecord(),
			new RecordsGroup
			{
				Children = [new ValueRecord()]
			}
		];

		// Act
		DatasetRecordBase? top = DatasetRecordTree.FindTopRecord(records, new ValueRecord());

		// Assert
		top
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FindTopRecord" />: a record of a group nested in a group is held by the top group.
	/// </summary>
	[Test]
	public void FindTopRecord_Returns_The_Group_That_Holds_A_Nested_Record()
	{
		// Arrange
		ValueRecord deep = new();

		RecordsGroup outer = new()
		{
			Children =
			[
				new ValueRecord(),
				new RecordsGroup
				{
					Children = [deep]
				}
			]
		};

		ObservableCollection<DatasetRecordBase> records = [new ValueRecord(), outer, new ValueRecord()];

		// Act
		DatasetRecordBase? top = DatasetRecordTree.FindTopRecord(records, deep);

		// Assert
		top
			.Should()
			.BeSameAs(outer);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FindTopRecord" />: a top-level record after a group is its own top record.
	/// </summary>
	[Test]
	public void FindTopRecord_Returns_The_Top_Level_Record_Itself()
	{
		// Arrange
		ValueRecord record = new();

		ObservableCollection<DatasetRecordBase> records =
		[
			new RecordsGroup
			{
				Children = [new ValueRecord()]
			},
			record
		];

		// Act
		DatasetRecordBase? top = DatasetRecordTree.FindTopRecord(records, record);

		// Assert
		top
			.Should()
			.BeSameAs(record);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Flatten" />: lists the records in the order of the walk, the last record first, each
	/// group before its records and the last of them first.
	/// </summary>
	[Test]
	public void Flatten_Lists_The_Records_In_The_Order_Of_The_Walk()
	{
		// Arrange
		ValueRecord first = new() { Value = RandomString.Create(5) };

		ValueRecord nested = new() { Value = RandomString.Create(5) };

		ValueRecord last = new() { Value = RandomString.Create(5) };

		ValueRecord inGroup = new() { Value = RandomString.Create(5) };

		RecordsGroup group = new() { Name = RandomString.Create(5) };

		group
			.Children
			.Add(inGroup);

		group
			.Children
			.Add(nested);

		DatasetRecordBase[] records = [first, group, last];

		// Act
		DatasetRecordBase[] result = [.. DatasetRecordTree.Flatten(records)];

		// Assert
		result
			.Should()
			.Equal(last, group, nested, inGroup, first);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Flatten" />: returns every record including nested group children.
	/// </summary>
	[Test]
	public void Flatten_Returns_Every_Record_Including_Nested_Group_Children()
	{
		// Arrange
		ValueRecord leaf1 = new() { Value = RandomString.Create(5) };

		ValueRecord leaf2 = new() { Value = RandomString.Create(5) };

		RecordsGroup nested = new() { Name = RandomString.Create(5) };

		nested
			.Children
			.Add(leaf2);

		RecordsGroup root = new() { Name = RandomString.Create(5) };

		root
			.Children
			.Add(leaf1);

		root
			.Children
			.Add(nested);

		DatasetRecordBase[] hierarchy = [root];

		// Act
		DatasetRecordBase[] result = [.. DatasetRecordTree.Flatten(hierarchy)];

		// Assert
		result
			.Should()
			.HaveCount(4);

		result
			.Should()
			.Contain([root, nested, leaf1, leaf2]);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.FlattenInOrder" />: lists the records as they stand, each group before its records.
	/// </summary>
	[Test]
	public void FlattenInOrder_Lists_The_Records_As_They_Stand()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord inner = new();

		ValueRecord afterInner = new();

		ValueRecord last = new();

		RecordsGroup innerGroup = new()
		{
			Children = [inner]
		};

		RecordsGroup group = new()
		{
			Children = [innerGroup, afterInner]
		};

		// Act
		DatasetRecordBase[] result = [.. DatasetRecordTree.FlattenInOrder([first, group, last])];

		// Assert
		result
			.Should()
			.Equal(first, group, innerGroup, inner, afterInner, last);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.HoldsSameRecords" />: the same records in another order are accepted.
	/// </summary>
	[Test]
	public void HoldsSameRecords_Accepts_The_Same_Records_In_Another_Order()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		// Act
		bool result = DatasetRecordTree.HoldsSameRecords([first, second, third], [third, first, second]);

		// Assert
		result
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.HoldsSameRecords" />: an order that adds a second copy of a record is refused, though
	/// it holds no other record.
	/// </summary>
	[Test]
	public void HoldsSameRecords_Rejects_An_Order_That_Adds_A_Copy_Of_A_Record()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		// Act
		bool result = DatasetRecordTree.HoldsSameRecords([first, second], [first, second, second]);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.HoldsSameRecords" />: an order that lost a record is refused.
	/// </summary>
	[Test]
	public void HoldsSameRecords_Rejects_An_Order_That_Loses_A_Record()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		// Act
		bool result = DatasetRecordTree.HoldsSameRecords([first, second, third], [first, third]);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.HoldsSameRecords" />: an order that repeats a record in place of another is refused,
	/// though it has as many records.
	/// </summary>
	[Test]
	public void HoldsSameRecords_Rejects_An_Order_That_Repeats_A_Record()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		// Act
		bool result = DatasetRecordTree.HoldsSameRecords([first, second, third], [first, first, third]);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.HoldsSameRecords" />: an order with a record that is not among the records is refused.
	/// </summary>
	[Test]
	public void HoldsSameRecords_Rejects_An_Order_With_A_Foreign_Record()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		// Act
		bool result = DatasetRecordTree.HoldsSameRecords([first, second], [first, new ValueRecord()]);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: a target index beyond the count is clamped to the last slot.
	/// </summary>
	[Test]
	public void Move_Clamps_Target_Index_Beyond_Count()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ObservableCollection<DatasetRecordBase> root = [a, b];

		// Act
		bool result = DatasetRecordTree.Move(root, a, root, 99);

		// Assert
		result
			.Should()
			.BeTrue();

		root
			.Should()
			.Equal(b, a);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: a target index beyond the count of another collection puts the record at its
	/// end.
	/// </summary>
	[Test]
	public void Move_Into_Another_Collection_Clamps_Target_Index()
	{
		// Arrange
		ValueRecord moved = new();

		ValueRecord child = new();

		RecordsGroup group = new()
		{
			Children = [child]
		};

		ObservableCollection<DatasetRecordBase> root = [moved, group];

		// Act
		bool result = DatasetRecordTree.Move(root, moved, group.Children, 99);

		// Assert
		result
			.Should()
			.BeTrue();

		group.Children
			.Should()
			.Equal(child, moved);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: moves a root record into a group, appended at the end.
	/// </summary>
	[Test]
	public void Move_Into_Group_Appends_At_End()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord x = new() { Value = "X" };

		RecordsGroup group = new() { Name = "group" };

		group
			.Children
			.Add(x);

		ObservableCollection<DatasetRecordBase> root = [a, group];

		// Act
		bool result = DatasetRecordTree.Move(root, a, group.Children, group.Children.Count);

		// Assert
		result
			.Should()
			.BeTrue();

		root
			.Should()
			.Equal(group);

		group.Children
			.Should()
			.Equal(x, a);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: moves a record out of a group back to the root.
	/// </summary>
	[Test]
	public void Move_Out_Of_Group_To_Root()
	{
		// Arrange
		ValueRecord x = new() { Value = "X" };

		ValueRecord y = new() { Value = "Y" };

		RecordsGroup group = new() { Name = "group" };

		group
			.Children
			.Add(x);

		group
			.Children
			.Add(y);

		ObservableCollection<DatasetRecordBase> root = [group];

		// Act
		bool result = DatasetRecordTree.Move(root, x, root, root.Count);

		// Assert
		result
			.Should()
			.BeTrue();

		group.Children
			.Should()
			.Equal(y);

		root
			.Should()
			.Equal(group, x);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: returns <c>false</c> and changes nothing when the record is absent.
	/// </summary>
	[Test]
	public void Move_Returns_False_When_Record_Absent()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord stranger = new() { Value = "stranger" };

		ObservableCollection<DatasetRecordBase> root = [a];

		// Act
		bool result = DatasetRecordTree.Move(root, stranger, root, 0);

		// Assert
		result
			.Should()
			.BeFalse();

		root
			.Should()
			.Equal(a);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: a record dropped onto its own top edge stays where it is.
	/// </summary>
	[Test]
	public void Move_Within_Collection_Leaves_A_Record_Dropped_On_Its_Own_Top_Edge()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ValueRecord c = new() { Value = "C" };

		ObservableCollection<DatasetRecordBase> root = [a, b, c];

		// Act: slot 1 is the top edge of "B" (index 1).
		bool result = DatasetRecordTree.Move(root, b, root, 1);

		// Assert
		result
			.Should()
			.BeFalse();

		root
			.Should()
			.Equal(a, b, c);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: dropping a record onto its own slot leaves the order unchanged, raises no
	/// collection notification and reports no move.
	/// </summary>
	[Test]
	public void Move_Within_Collection_NoOp_Raises_No_Notification()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ValueRecord c = new() { Value = "C" };

		ObservableCollection<DatasetRecordBase> root = [a, b, c];

		bool raised = false;

		root.CollectionChanged += (_, _) => raised = true;

		// Act: slot 2 for "B" (index 1) resolves to its own position.
		bool result = DatasetRecordTree.Move(root, b, root, 2);

		// Assert
		result
			.Should()
			.BeFalse();

		root
			.Should()
			.Equal(a, b, c);

		raised
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: within one collection, moves the record toward the end.
	/// </summary>
	[Test]
	public void Move_Within_Collection_Reorders_Down()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ValueRecord c = new() { Value = "C" };

		ObservableCollection<DatasetRecordBase> root = [a, b, c];

		// Act
		bool result = DatasetRecordTree.Move(root, a, root, 3);

		// Assert
		result
			.Should()
			.BeTrue();

		root
			.Should()
			.Equal(b, c, a);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: within one collection, moves the record toward the start.
	/// </summary>
	[Test]
	public void Move_Within_Collection_Reorders_Up()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ValueRecord c = new() { Value = "C" };

		ObservableCollection<DatasetRecordBase> root = [a, b, c];

		// Act
		bool result = DatasetRecordTree.Move(root, c, root, 0);

		// Assert
		result
			.Should()
			.BeTrue();

		root
			.Should()
			.Equal(c, a, b);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Move" />: within one collection, a record moved toward the start takes the slot it was
	/// dropped on.
	/// </summary>
	[Test]
	public void Move_Within_Collection_Reorders_Up_To_The_Slot()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ValueRecord c = new() { Value = "C" };

		ObservableCollection<DatasetRecordBase> root = [a, b, c];

		// Act
		bool result = DatasetRecordTree.Move(root, c, root, 1);

		// Assert
		result
			.Should()
			.BeTrue();

		root
			.Should()
			.Equal(a, c, b);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Sort" />: groups come first, then key and value records, then value records, whatever
	/// the direction.
	/// </summary>
	[Test]
	public void Sort_Puts_Groups_First_And_Values_Last([Values] ListSortDirection direction)
	{
		// Arrange
		RecordsGroup group = new()
		{
			Name = RandomString.Create(10)
		};

		KeyValueRecord keyValue = new()
		{
			Key = RandomString.Create(10)
		};

		ValueRecord value = new()
		{
			Value = RandomString.Create(10)
		};

		ObservableCollection<DatasetRecordBase> records = [value, keyValue, group];

		// Act
		bool result = DatasetRecordTree.Sort(records, direction);

		// Assert
		result
			.Should()
			.BeTrue();

		records
			.Should()
			.Equal(group, keyValue, value);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Sort" />: sorts groups, key-value records, and values in the specified direction.
	/// </summary>
	[Test]
	public void Sort_Sorts_Groups_KeyValues_And_Values_In_Specified_Direction([Values] ListSortDirection direction)
	{
		// Arrange
		RecordsGroup groupA = new() { Name = "A" };

		RecordsGroup groupB = new() { Name = "B" };

		// The values go the other way than the keys, which the records follow.
		KeyValueRecord kvX = new() { Key = "X", Value = "2" };

		KeyValueRecord kvY = new() { Key = "Y", Value = "1" };

		ValueRecord vP = new() { Value = "P" };

		ValueRecord vQ = new() { Value = "Q" };

		ObservableCollection<DatasetRecordBase> records = [groupB, kvY, vQ, kvX, vP, groupA];

		// Act
		bool result = DatasetRecordTree.Sort(records, direction);

		// Assert
		result
			.Should()
			.BeTrue();

		RecordsGroup[] groups = [.. records.OfType<RecordsGroup>()];

		KeyValueRecord[] keyValueRecords = [.. records.OfType<KeyValueRecord>()];

		ValueRecord[] values = [.. records.OfType<ValueRecord>()];

		if (direction == ListSortDirection.Ascending)
		{
			groups
				.Select(x => x.Name)
				.Should()
				.Equal("A", "B");

			keyValueRecords
				.Select(x => x.Key)
				.Should()
				.Equal("X", "Y");

			values
				.Select(x => x.Value)
				.Should()
				.Equal("P", "Q");
		}
		else
		{
			groups
				.Select(x => x.Name)
				.Should()
				.Equal("B", "A");

			keyValueRecords
				.Select(x => x.Key)
				.Should()
				.Equal("Y", "X");

			values
				.Select(x => x.Value)
				.Should()
				.Equal("Q", "P");
		}
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.Sort" />: the records of the groups are sorted too, at any depth.
	/// </summary>
	[Test]
	public void Sort_Sorts_The_Records_Of_Nested_Groups()
	{
		// Arrange
		ValueRecord first = new()
		{
			Value = "a"
		};

		ValueRecord second = new()
		{
			Value = "b"
		};

		RecordsGroup inner = new()
		{
			Children = [second, first]
		};

		RecordsGroup outer = new()
		{
			Children = [inner]
		};

		ObservableCollection<DatasetRecordBase> records = [outer];

		// Act
		DatasetRecordTree.Sort(records, ListSortDirection.Ascending);

		// Assert
		inner.Children
			.Should()
			.Equal(first, second);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: a null context (empty surface) appends to the root.
	/// </summary>
	[Test]
	public void TryResolveTarget_Empty_Surface_Appends_To_Root()
	{
		// Arrange
		ValueRecord dragged = new() { Value = "dragged" };

		ValueRecord a = new() { Value = "A" };

		ObservableCollection<DatasetRecordBase> root = [a];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(
			root,
			dragged,
			null,
			0.5,
			out ObservableCollection<DatasetRecordBase> target,
			out int index,
			out DropPlacement placement);

		// Assert
		result
			.Should()
			.BeTrue();

		target
			.Should()
			.BeSameAs(root);

		index
			.Should()
			.Be(root.Count);

		placement
			.Should()
			.Be(DropPlacement.After);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: a group dropped onto another group goes into it, at the end.
	/// </summary>
	[Test]
	public void TryResolveTarget_Group_Into_Another_Group_Targets_Its_Children()
	{
		// Arrange
		RecordsGroup dragged = new()
		{
			Name = "dragged"
		};

		RecordsGroup other = new()
		{
			Children = [new ValueRecord()],
			Name = "other"
		};

		ObservableCollection<DatasetRecordBase> root = [dragged, other];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(
			root,
			dragged,
			other,
			0.5,
			out ObservableCollection<DatasetRecordBase> target,
			out int index,
			out DropPlacement placement);

		// Assert
		result
			.Should()
			.BeTrue();

		target
			.Should()
			.BeSameAs(other.Children);

		index
			.Should()
			.Be(other.Children.Count);

		placement
			.Should()
			.Be(DropPlacement.Into);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: refuses to drop a group into one of its descendants.
	/// </summary>
	[Test]
	public void TryResolveTarget_Group_Into_Descendant_Returns_False()
	{
		// Arrange
		RecordsGroup descendant = new() { Name = "descendant" };

		RecordsGroup group = new() { Name = "group" };

		group
			.Children
			.Add(descendant);

		ObservableCollection<DatasetRecordBase> root = [group];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(root, group, descendant, 0.5, out _, out _, out _);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: refuses to drop a group into itself.
	/// </summary>
	[Test]
	public void TryResolveTarget_Group_Into_Itself_Returns_False()
	{
		// Arrange
		RecordsGroup group = new() { Name = "group" };

		ObservableCollection<DatasetRecordBase> root = [group];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(root, group, group, 0.5, out _, out _, out _);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: refuses to drop a group next to one of its own records.
	/// </summary>
	[Test]
	public void TryResolveTarget_Group_Onto_A_Record_Inside_It_Returns_False()
	{
		// Arrange
		ValueRecord child = new();

		RecordsGroup group = new()
		{
			Children = [child]
		};

		ObservableCollection<DatasetRecordBase> root = [group];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(root, group, child, 0.8, out _, out _, out _);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: a group context targets its children, appended at the end.
	/// </summary>
	[Test]
	public void TryResolveTarget_Group_Targets_Children_At_End()
	{
		// Arrange
		ValueRecord dragged = new() { Value = "dragged" };

		ValueRecord x = new() { Value = "X" };

		RecordsGroup group = new() { Name = "group" };

		group
			.Children
			.Add(x);

		ObservableCollection<DatasetRecordBase> root = [group];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(
			root,
			dragged,
			group,
			0.9,
			out ObservableCollection<DatasetRecordBase> target,
			out int index,
			out DropPlacement placement);

		// Assert
		result
			.Should()
			.BeTrue();

		target
			.Should()
			.BeSameAs(group.Children);

		index
			.Should()
			.Be(group.Children.Count);

		placement
			.Should()
			.Be(DropPlacement.Into);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: refuses to drop a record onto itself.
	/// </summary>
	[Test]
	public void TryResolveTarget_Onto_Itself_Returns_False()
	{
		// Arrange
		ValueRecord a = new() { Value = "A" };

		ObservableCollection<DatasetRecordBase> root = [a];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(root, a, a, 0.5, out _, out _, out _);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: over a record's lower half inserts after it.
	/// </summary>
	[Test]
	public void TryResolveTarget_Record_Lower_Half_Inserts_After()
	{
		// Arrange
		ValueRecord dragged = new() { Value = "dragged" };

		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ObservableCollection<DatasetRecordBase> root = [a, b];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(
			root,
			dragged,
			b,
			0.8,
			out ObservableCollection<DatasetRecordBase> target,
			out int index,
			out DropPlacement placement);

		// Assert
		result
			.Should()
			.BeTrue();

		target
			.Should()
			.BeSameAs(root);

		placement
			.Should()
			.Be(DropPlacement.After);

		index
			.Should()
			.Be(2);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: over the middle of a record inserts before it, as over its upper
	/// half.
	/// </summary>
	[Test]
	public void TryResolveTarget_Record_Middle_Inserts_Before()
	{
		// Arrange
		ValueRecord dragged = new() { Value = "dragged" };

		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ObservableCollection<DatasetRecordBase> root = [a, b];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(
			root,
			dragged,
			b,
			0.5,
			out _,
			out _,
			out DropPlacement placement);

		// Assert
		result
			.Should()
			.BeTrue();

		placement
			.Should()
			.Be(DropPlacement.Before);
	}

	/// <summary>
	/// <see cref="DatasetRecordTree.TryResolveTarget" />: over a record's upper half inserts before it.
	/// </summary>
	[Test]
	public void TryResolveTarget_Record_Upper_Half_Inserts_Before()
	{
		// Arrange
		ValueRecord dragged = new() { Value = "dragged" };

		ValueRecord a = new() { Value = "A" };

		ValueRecord b = new() { Value = "B" };

		ObservableCollection<DatasetRecordBase> root = [a, b];

		// Act
		bool result = DatasetRecordTree.TryResolveTarget(
			root,
			dragged,
			b,
			0.2,
			out _,
			out int index,
			out DropPlacement placement);

		// Assert
		result
			.Should()
			.BeTrue();

		placement
			.Should()
			.Be(DropPlacement.Before);

		index
			.Should()
			.Be(1);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a collapsed group of <paramref name="children" />.
	/// </summary>
	private static RecordsGroup CreateCollapsedGroup(params DatasetRecordBase[] children)
	{
		return new()
		{
			Children = [.. children],
			IsExpanded = false
		};
	}
	#endregion
}
