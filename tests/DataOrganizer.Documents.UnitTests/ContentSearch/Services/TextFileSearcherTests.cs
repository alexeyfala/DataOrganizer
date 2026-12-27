using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using NSubstitute;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="TextFileSearcher" /> type.
/// </summary>
[TestFixture]
internal sealed class TextFileSearcherTests
{
	#region Methods
	/// <summary>
	/// <see cref="TextFileSearcher.CanSearch" />: only text files are read, not datasets.
	/// </summary>
	[TestCase(EntityKind.File, true)]
	[TestCase(EntityKind.Dataset, false)]
	public void CanSearch_Takes_Only_Text_Files(EntityKind kind, bool expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(kind: kind);

		using AutoMock mock = AutoMock.GetLoose();

		TextFileSearcher sut = mock.Create<TextFileSearcher>();

		// Act
		bool canSearch = sut.CanSearch(file);

		// Assert
		canSearch
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="TextFileSearcher.SearchAsync" />: no more matches come than the limit allows.
	/// </summary>
	[Test]
	public async Task SearchAsync_Ends_At_The_Limit()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedFileTextReader fileTextReader = Substitute.For<IUnlockedFileTextReader>();

			fileTextReader
				.ReadUnlockedAsync(file)
				.Returns(new FileTextReading
				{
					Status = FileTextStatus.Text,
					Text = "x x x"
				});

			builder.RegisterInstance(fileTextReader);
		});

		TextFileSearcher sut = mock.Create<TextFileSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			file,
			TextQueryFactory.CreateTextQuery("x"),
			2,
			CancellationToken.None);

		// Assert
		result.Matches
			.Should()
			.HaveCount(2);
	}

	/// <summary>
	/// <see cref="TextFileSearcher.SearchAsync" />: a search cancelled while the file is read does not go through its text.
	/// </summary>
	[Test]
	public async Task SearchAsync_Ends_Inside_A_File_Once_Cancelled()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using CancellationTokenSource cancellation = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedFileTextReader fileTextReader = Substitute.For<IUnlockedFileTextReader>();

			fileTextReader
				.ReadUnlockedAsync(file)
				.Returns(_ =>
				{
					cancellation.Cancel();

					return new FileTextReading
					{
						Status = FileTextStatus.Text,
						Text = "x x x"
					};
				});

			builder.RegisterInstance(fileTextReader);
		});

		TextFileSearcher sut = mock.Create<TextFileSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			file,
			TextQueryFactory.CreateTextQuery("x"),
			10,
			cancellation.Token);

		// Assert
		result.Matches
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="TextFileSearcher.SearchAsync" />: a file without text counts as searched, a closed and a damaged one do
	/// not.
	/// </summary>
	[TestCase(FileTextStatus.Text, ObjectSearchStatus.Searched)]
	[TestCase(FileTextStatus.Empty, ObjectSearchStatus.Searched)]
	[TestCase(FileTextStatus.NotText, ObjectSearchStatus.Searched)]
	[TestCase(FileTextStatus.Closed, ObjectSearchStatus.Closed)]
	[TestCase(FileTextStatus.Damaged, ObjectSearchStatus.Unreadable)]
	public async Task SearchAsync_Tells_What_Came_Of_The_File(FileTextStatus status, ObjectSearchStatus expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IUnlockedFileTextReader fileTextReader = Substitute.For<IUnlockedFileTextReader>();

			fileTextReader
				.ReadUnlockedAsync(file)
				.Returns(new FileTextReading { Status = status });

			builder.RegisterInstance(fileTextReader);
		});

		TextFileSearcher sut = mock.Create<TextFileSearcher>();

		// Act
		ObjectSearchResult result = await sut.SearchAsync(
			file,
			TextQueryFactory.CreateTextQuery("x"),
			10,
			CancellationToken.None);

		// Assert
		result.Status
			.Should()
			.Be(expected);

		result.Item
			.Should()
			.BeSameAs(file);
	}
	#endregion
}
