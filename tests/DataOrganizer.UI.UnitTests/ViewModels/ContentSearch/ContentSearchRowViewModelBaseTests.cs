using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.ContentSearch;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="ContentSearchRowViewModelBase" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchRowViewModelBaseTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearchRowViewModelBase.CreateTarget" />: each row describes its own place, a note that of its group or
	/// record; a group whose name does not match has no query of its own, and the row of the object has no place.
	/// </summary>
	[Test]
	public void CreateTarget_Describes_The_Place_Of_Each_Row()
	{
		// Arrange
		TextQuery query = TextQueryFactory.CreateTextQuery();

		TextMatch note = SearchResultFactory.CreateTextMatch(offset: 7);

		FoundObjectRowViewModel foundObject = new(
			SearchResultFactory.CreateObjectSearchResult(matches:
			[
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

		// Act
		object?[] targets = [.. foundObject.MatchRows.Prepend(foundObject).Select(x => x.CreateTarget(query))];

		// Assert
		targets
			.Should()
			.Equal(
				null,
				EditorTargetFactory.CreateRecordTarget("needle", position: 1, query, isGroup: true),
				EditorTargetFactory.CreateRecordTarget("noted", position: 2, isGroup: true),
				EditorTargetFactory.CreateRecordTarget("noted", position: 2, query, isGroup: true, noteOffset: 7),
				EditorTargetFactory.CreateRecordTarget("key", position: 3, query),
				EditorTargetFactory.CreateRecordTarget("key", position: 3, query, noteOffset: 7),
				EditorTargetFactory.CreateRecordTarget(name: null, position: 4, query),
				EditorTargetFactory.CreateTextTarget(query, offset: 12));
	}
	#endregion
}
