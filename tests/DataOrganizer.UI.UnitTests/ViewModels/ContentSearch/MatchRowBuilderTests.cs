using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.ContentSearch;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="MatchRowBuilder" /> type.
/// </summary>
[TestFixture]
internal sealed class MatchRowBuilderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MatchRowBuilder.Build" />: the records of a group follow its path, again after another group and also when
	/// both groups have one name, and a record outside groups follows none.
	/// </summary>
	[Test]
	public void Build_Heads_The_Records_Of_Each_Group()
	{
		// Arrange
		FoundGroup outer = SearchResultFactory.CreateFoundGroup("Work", position: 0);

		FoundGroup inner = SearchResultFactory.CreateFoundGroup("Bases", position: 2, outerPath: "Work / ");

		FoundGroup namesake = SearchResultFactory.CreateFoundGroup("Work", position: 5);

		// Act
		ContentSearchRowViewModelBase[] rows =
		[
			.. MatchRowBuilder.Build(
				ItemDtoFactory.CreateFileDto(),
				[
					SearchResultFactory.CreateRecordMatch(key: null, "1", outer),
					SearchResultFactory.CreateRecordMatch(key: null, "2", outer),
					SearchResultFactory.CreateRecordMatch(key: null, "3", inner),
					SearchResultFactory.CreateRecordMatch(key: null, "4", outer),
					SearchResultFactory.CreateRecordMatch(key: null, "5", namesake),
					SearchResultFactory.CreateRecordMatch(key: null, "6")
				],
				TextQueryFactory.CreateTextQuery())
		];

		// Assert
		rows.Select(static x => x.Name)
			.Should()
			.Equal("Work", "1", "2", "Work / Bases", "3", "Work", "4", "Work", "5", "6");

		rows.Cast<DatasetRowViewModelBase>().Select(static x => x.Level)
			.Should()
			.Equal(0, 1, 1, 0, 1, 0, 1, 0, 1, 0);
	}

	/// <summary>
	/// <see cref="MatchRowBuilder.Build" />: only the row of a group found by its name takes the query, and the records found
	/// in that group follow it without a second path.
	/// </summary>
	[Test]
	public void Build_Highlights_Only_A_Group_Found_By_Its_Name()
	{
		// Arrange
		TextQuery query = TextQueryFactory.CreateTextQuery();

		FoundGroup found = SearchResultFactory.CreateFoundGroup("needle", position: 0);

		FoundGroup inner = SearchResultFactory.CreateFoundGroup("inner", position: 2, outerPath: "needle / ");

		FoundGroup foundByNote = SearchResultFactory.CreateFoundGroup("other", position: 4);

		// Act
		ContentSearchRowViewModelBase[] rows =
		[
			.. MatchRowBuilder.Build(
				ItemDtoFactory.CreateFileDto(),
				[
					SearchResultFactory.CreateGroupMatch(found),
					SearchResultFactory.CreateRecordMatch(group: found),
					SearchResultFactory.CreateRecordMatch(group: inner),
					SearchResultFactory.CreateGroupMatch(foundByNote, isNameMatch: false, SearchResultFactory.CreateTextMatch())
				],
				query)
		];

		// Assert
		rows.OfType<GroupRowViewModel>().Select(static x => x.Query)
			.Should()
			.Equal(query, null, null);
	}

	/// <summary>
	/// <see cref="MatchRowBuilder.Build" />: the match in the note of the object is not shifted, unlike one in the note of a
	/// record.
	/// </summary>
	[Test]
	public void Build_Leaves_The_Note_Of_The_Object_Unshifted()
	{
		// Arrange
		TextMatch note = SearchResultFactory.CreateTextMatch();

		// Act
		ContentSearchRowViewModelBase[] rows =
		[
			.. MatchRowBuilder.Build(
				ItemDtoFactory.CreateFileDto(),
				[
					new ObjectNoteMatch(note),
					SearchResultFactory.CreateRecordMatch(noteMatch: note)
				],
				TextQueryFactory.CreateTextQuery())
		];

		// Assert
		rows.Select(static x => x.GetType())
			.Should()
			.Equal(typeof(ObjectNoteRowViewModel), typeof(KeyValueRowViewModel), typeof(NoteMatchRowViewModel));

		rows.OfType<NoteRowViewModelBase>().Select(static x => x.Level)
			.Should()
			.Equal(0, 1);
	}

	/// <summary>
	/// <see cref="MatchRowBuilder.Build" />: a match in a note stands below its group or record, one step further.
	/// </summary>
	[Test]
	public void Build_Puts_A_Note_Below_Its_Owner()
	{
		// Arrange
		FoundGroup group = SearchResultFactory.CreateFoundGroup();

		TextMatch note = SearchResultFactory.CreateTextMatch();

		// Act
		ContentSearchRowViewModelBase[] rows =
		[
			.. MatchRowBuilder.Build(
				ItemDtoFactory.CreateFileDto(),
				[
					SearchResultFactory.CreateGroupMatch(group, noteMatch: note),
					SearchResultFactory.CreateRecordMatch(group: group, noteMatch: note),
					SearchResultFactory.CreateRecordMatch(noteMatch: note)
				],
				TextQueryFactory.CreateTextQuery())
		];

		// Assert
		rows.Select(static x => x.GetType())
			.Should()
			.Equal(
				typeof(GroupRowViewModel),
				typeof(NoteMatchRowViewModel),
				typeof(KeyValueRowViewModel),
				typeof(NoteMatchRowViewModel),
				typeof(KeyValueRowViewModel),
				typeof(NoteMatchRowViewModel));

		rows.OfType<NoteMatchRowViewModel>().Select(static x => x.Level)
			.Should()
			.Equal(1, 2, 1);
	}
	#endregion
}
