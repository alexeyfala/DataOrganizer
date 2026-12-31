using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Helpers;

/// <summary>
/// Tests of <see cref="RecordTargetFinder" /> type.
/// </summary>
[TestFixture]
internal sealed class RecordTargetFinderTests
{
	#region Methods
	/// <summary>
	/// <see cref="RecordTargetFinder.Find" />: a match of the same kind with the same name comes before a nearer one of another
	/// name or kind.
	/// </summary>
	[Test]
	public void Find_Prefers_The_Same_Name_And_Kind([Values] bool isGroup)
	{
		// Arrange
		KeyValueRecord record = new()
		{
			Key = "needle"
		};

		RecordsGroup group = new()
		{
			Name = "needle"
		};

		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				Key = "other needle"
			},
			new ValueRecord
			{
				Value = "needle"
			},
			record,
			group
		];

		// The match of the other kind stands at the place of the target.
		RecordTarget target = EditorTargetFactory.CreateRecordTarget(
			"needle",
			position: isGroup ? 2 : 3,
			TextQueryFactory.CreateTextQuery(),
			isGroup);

		// Act
		DatasetRecordBase? found = RecordTargetFinder.Find(records, target);

		// Assert
		found
			.Should()
			.BeSameAs(isGroup ? group : record);
	}

	/// <summary>
	/// <see cref="RecordTargetFinder.Find" />: a group that only holds the matches is found by its name alone, not by a record
	/// with that key.
	/// </summary>
	[TestCase("group", true)]
	[TestCase("renamed", false)]
	public void Find_Takes_A_Group_Without_A_Query_By_Its_Name(string name, bool isFound)
	{
		// Arrange
		RecordsGroup group = new()
		{
			Name = name
		};

		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				Key = "group"
			},
			group
		];

		RecordTarget target = EditorTargetFactory.CreateRecordTarget("group", isGroup: true);

		// Act
		DatasetRecordBase? found = RecordTargetFinder.Find(records, target);

		// Assert
		found
			.Should()
			.BeSameAs(isFound ? group : null);
	}

	/// <summary>
	/// <see cref="RecordTargetFinder.Find" />: a dataset that lost every match gives nothing, though the record is still there.
	/// </summary>
	[Test]
	public void Find_Takes_Nothing_Without_A_Match()
	{
		// Arrange
		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				Key = "key",
				Value = "edited"
			}
		];

		TextQuery query = TextQueryFactory.CreateTextQuery();

		// Act
		DatasetRecordBase? found = RecordTargetFinder.Find(records, EditorTargetFactory.CreateRecordTarget("key", query: query));

		// Assert
		found
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="RecordTargetFinder.Find" />: once the record matches no more, the nearest other match takes its place, one
	/// in a group too.
	/// </summary>
	[Test]
	public void Find_Takes_The_Nearest_Other_Match()
	{
		// Arrange
		ValueRecord nearest = new()
		{
			IsHidden = true,
			Value = "needle"
		};

		DatasetRecordBase[] records =
		[
			new ValueRecord
			{
				Value = "needle"
			},
			new KeyValueRecord(),
			new KeyValueRecord
			{
				Key = "key",
				Value = "edited"
			},
			new RecordsGroup
			{
				Children = [nearest]
			}
		];

		RecordTarget target = EditorTargetFactory.CreateRecordTarget(
			"key",
			position: 3,
			TextQueryFactory.CreateTextQuery());

		// Act
		DatasetRecordBase? found = RecordTargetFinder.Find(records, target);

		// Assert
		found
			.Should()
			.BeSameAs(nearest);
	}

	/// <summary>
	/// <see cref="RecordTargetFinder.Find" />: of several matches with the same name, the one nearest to the place of the target
	/// is found, on either side of it.
	/// </summary>
	[TestCase(0, 0)]
	[TestCase(1, 0)]
	[TestCase(2, 3)]
	[TestCase(9, 3)]
	public void Find_Takes_The_Nearest_Record_Of_The_Same_Name(int position, int expected)
	{
		// Arrange
		DatasetRecordBase[] records =
		[
			new KeyValueRecord
			{
				Key = "key",
				Note = "needle"
			},
			// The same key without a match.
			new KeyValueRecord
			{
				Key = "key"
			},
			new KeyValueRecord
			{
				Key = "needle"
			},
			new KeyValueRecord
			{
				Key = "key",
				Value = "needle"
			}
		];

		RecordTarget target = EditorTargetFactory.CreateRecordTarget(
			"key",
			position,
			TextQueryFactory.CreateTextQuery());

		// Act
		DatasetRecordBase? found = RecordTargetFinder.Find(records, target);

		// Assert
		found
			.Should()
			.BeSameAs(records[expected]);
	}
	#endregion
}
