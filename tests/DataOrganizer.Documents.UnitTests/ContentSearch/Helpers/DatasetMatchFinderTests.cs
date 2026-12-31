using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using System.Linq;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Helpers;

/// <summary>
/// Tests of <see cref="DatasetMatchFinder" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetMatchFinderTests
{
	#region Methods
	/// <summary>
	/// <see cref="DatasetMatchFinder.Find" />: a hidden value is searched and stays out of the match.
	/// </summary>
	[TestCase("a needle", true)]
	[TestCase("a secret", false)]
	public void Find_Keeps_A_Hidden_Value_Out_Of_The_Match(string value, bool isValueMatch)
	{
		// Arrange
		KeyValueRecord record = new()
		{
			IsHidden = true,
			Key = "needle",
			Value = value
		};

		// Act
		ContentMatchBase[] matches = [.. DatasetMatchFinder.Find([record], TextQueryFactory.CreateTextQuery())];

		// Assert
		RecordMatch match = matches
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<RecordMatch>()
			.Subject;

		match.IsHidden
			.Should()
			.BeTrue();

		match.IsValueMatch
			.Should()
			.Be(isValueMatch);

		match.ToString()
			.Should()
			.NotContain(value);
	}

	/// <summary>
	/// <see cref="DatasetMatchFinder.Find" />: an empty value has nothing to hide, as in the dataset editor.
	/// </summary>
	[Test]
	public void Find_Leaves_An_Empty_Value_Open([Values(null, "")] string? value)
	{
		// Arrange
		KeyValueRecord record = new()
		{
			IsHidden = true,
			Key = "needle",
			Value = value
		};

		// Act
		ContentMatchBase[] matches = [.. DatasetMatchFinder.Find([record], TextQueryFactory.CreateTextQuery())];

		// Assert
		matches.OfType<RecordMatch>().Select(static x => x.IsHidden)
			.Should()
			.Equal(false);
	}

	/// <summary>
	/// <see cref="DatasetMatchFinder.Find" />: the name and the note of a group are searched, and both make one match.
	/// </summary>
	[TestCase("needle", "other", true, false)]
	[TestCase("other", "a needle", false, true)]
	[TestCase("needle", "a needle", true, true)]
	public void Find_Takes_A_Group_Once(
		string name,
		string note,
		bool isNameMatch,
		bool isNoteMatch)
	{
		// Arrange
		RecordsGroup group = new()
		{
			Name = name,
			Note = note
		};

		// Act
		ContentMatchBase[] matches = [.. DatasetMatchFinder.Find([group], TextQueryFactory.CreateTextQuery())];

		// Assert
		GroupMatch match = matches
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<GroupMatch>()
			.Subject;

		bool hasNoteMatch = match.NoteMatch is not null;

		match.IsNameMatch
			.Should()
			.Be(isNameMatch);

		hasNoteMatch
			.Should()
			.Be(isNoteMatch);
	}

	/// <summary>
	/// <see cref="DatasetMatchFinder.Find" />: the key, the value and the note of a record are searched, and however many of
	/// them match, the record is one match.
	/// </summary>
	[TestCase("needle", "other", "other", 1)]
	[TestCase("other", "needle", "other", 1)]
	[TestCase("other", "other", "a needle\nand a needle", 1)]
	[TestCase("needle", "needle", "needle", 1)]
	[TestCase("other", "other", "other", 0)]
	[TestCase(null, null, null, 0)]
	public void Find_Takes_A_Record_Once(
		string? key,
		string? value,
		string? note,
		int expected)
	{
		// Arrange
		KeyValueRecord record = new()
		{
			Key = key,
			Note = note,
			Value = value
		};

		// Act
		ContentMatchBase[] matches = [.. DatasetMatchFinder.Find([record], TextQueryFactory.CreateTextQuery())];

		// Assert
		matches
			.Should()
			.HaveCount(expected);
	}

	/// <summary>
	/// <see cref="DatasetMatchFinder.Find" />: the match tells whether the value is a link, a hidden one too, as its mask does
	/// not.
	/// </summary>
	[Test]
	public void Find_Tells_A_Link([Values] bool isHidden, [Values] bool isLink)
	{
		// Arrange
		ValueRecord record = new()
		{
			IsHidden = isHidden,
			Value = isLink ? "https://example.com/needle" : "needle"
		};

		// Act
		ContentMatchBase[] matches = [.. DatasetMatchFinder.Find([record], TextQueryFactory.CreateTextQuery())];

		// Assert
		matches.OfType<RecordMatch>().Select(static x => x.IsLink)
			.Should()
			.Equal(isLink);
	}

	/// <summary>
	/// <see cref="DatasetMatchFinder.Find" />: each match has the place of its group or record among all of them and the
	/// names of the groups on the way.
	/// </summary>
	[Test]
	public void Find_Tells_The_Place_Of_Each_Match()
	{
		// Arrange
		DatasetRecordBase[] records =
		[
			new ValueRecord { Value = "other" },
			new RecordsGroup
			{
				Children =
				[
					new RecordsGroup
					{
						Children = [new ValueRecord { Value = "first needle" }],
						Name = "needles"
					},
					new ValueRecord { Value = "second needle" }
				],
				Name = "Work"
			},
			new ValueRecord { Value = "third needle" }
		];

		// Act
		ContentMatchBase[] matches = [.. DatasetMatchFinder.Find(records, TextQueryFactory.CreateTextQuery())];

		// Assert
		matches.Select(static x => x is GroupMatch group ? group.Group.Path : ((RecordMatch)x).Value)
			.Should()
			.Equal("Work / needles", "first needle", "second needle", "third needle");

		matches.Select(static x => x is GroupMatch group ? group.Group.Position : ((RecordMatch)x).Position)
			.Should()
			.Equal(2, 3, 4, 5);

		matches.OfType<RecordMatch>().Select(static x => x.Group?.Path)
			.Should()
			.Equal("Work / needles", "Work", null);
	}
	#endregion
}
