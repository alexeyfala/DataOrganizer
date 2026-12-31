using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.ContentSearch;
using NSubstitute;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="MatchRowViewModelBase" /> type.
/// </summary>
[TestFixture]
internal sealed class MatchRowViewModelBaseTests
{
	#region Methods
	/// <summary>
	/// <see cref="MatchRowViewModelBase.Open" />: each row opens its own place, the note of a group or a record that of its
	/// owner; a group whose name does not match has no query of its own, and the note of the object opens by itself.
	/// </summary>
	[Test]
	public void Open_Opens_The_Place_Of_Each_Row()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		TextQuery query = TextQueryFactory.CreateTextQuery();

		TextMatch note = SearchResultFactory.CreateTextMatch(offset: 7);

		FoundObjectRowViewModel foundObject = new(
			SearchResultFactory.CreateObjectSearchResult(file, matches:
			[
				new ObjectNoteMatch(SearchResultFactory.CreateTextMatch(offset: 5)),
				SearchResultFactory.CreateGroupMatch(SearchResultFactory.CreateFoundGroup("needle", position: 1)),
				SearchResultFactory.CreateGroupMatch(
					SearchResultFactory.CreateFoundGroup("noted", position: 2),
					isNameMatch: false,
					noteMatch: note),
				SearchResultFactory.CreateRecordMatch(noteMatch: note, position: 3),
				SearchResultFactory.CreateRecordMatch(key: null, position: 4),
				SearchResultFactory.CreateTextMatch(offset: 12)
			]),
			query);

		List<EditorTargetBase> targets = [];

		IMatchOpener opener = Substitute.For<IMatchOpener>();

		opener.Open(file, Arg.Do<EditorTargetBase>(targets.Add));

		// Act
		foreach (MatchRowViewModelBase row in foundObject.MatchRows)
		{
			row.Open(opener, query);
		}

		// Assert
		targets
			.Should()
			.Equal(
				EditorTargetFactory.CreateRecordTarget("needle", position: 1, query, isGroup: true),
				EditorTargetFactory.CreateRecordTarget("noted", position: 2, isGroup: true),
				EditorTargetFactory.CreateRecordTarget("noted", position: 2, query, isGroup: true, noteOffset: 7),
				EditorTargetFactory.CreateRecordTarget("key", position: 3, query),
				EditorTargetFactory.CreateRecordTarget("key", position: 3, query, noteOffset: 7),
				EditorTargetFactory.CreateRecordTarget(name: null, position: 4, query),
				EditorTargetFactory.CreateTextTarget(query, offset: 12));

		opener.Received(1).OpenNote(
			file,
			query,
			5);
	}
	#endregion
}
