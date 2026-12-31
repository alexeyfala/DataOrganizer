using AwesomeAssertions;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.ContentSearch;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="FoundObjectRowViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class FoundObjectRowViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="FoundObjectRowViewModel.FolderPath" />: the folders come from the root of the tree down to the object.
	/// </summary>
	[Test]
	public void FolderPath_Names_The_Folders_From_The_Root_Down()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto(children: [file]);

		FolderDto outer = ItemDtoFactory.CreateFolderDto(children: [inner]);

		// Act
		FoundObjectRowViewModel sut = new(SearchResultFactory.CreateObjectSearchResult(file), TextQueryFactory.CreateTextQuery());

		// Assert
		sut.FolderPath
			.Should()
			.Be($"{outer.Name}/{inner.Name}");
	}
	#endregion
}
