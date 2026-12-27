using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Constants;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="ContentSearcher" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearcherTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: each object goes to the searcher of its kind, in the order of the request;
	/// an object of no searcher is left out.
	/// </summary>
	[Test]
	public async Task SearchAsync_Asks_The_Searcher_Of_Each_Object_In_Turn()
	{
		// Arrange
		ExplorerItemDtoBase[] objects = [.. ItemDtoFactory.CreateFileDtos(4)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher even = Substitute.For<IObjectSearcher>();

			IObjectSearcher odd = Substitute.For<IObjectSearcher>();

			even
				.CanSearch(Arg.Is<ExplorerItemDtoBase>(x => x == objects[0] || x == objects[2]))
				.Returns(true);

			even
				.SearchAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					TextQueryFactory.CreateTextQuery(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(static x => SearchResultFactory.CreateObjectSearchResult(x.Arg<ExplorerItemDtoBase>(), matchCount: 1));

			odd
				.CanSearch(objects[1])
				.Returns(true);

			odd
				.SearchAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					TextQueryFactory.CreateTextQuery(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(static x => SearchResultFactory.CreateObjectSearchResult(x.Arg<ExplorerItemDtoBase>(), matchCount: 2));

			builder.RegisterInstance(even);

			builder.RegisterInstance(odd);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = objects,
			Query = TextQueryFactory.CreateTextQuery()
		};

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		results.Select(static x => x.Item)
			.Should()
			.Equal(objects[0], objects[1], objects[2]);

		results.Select(static x => x.Matches.Count)
			.Should()
			.Equal(1, 2, 1);
	}

	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: the last object may fill what is left of the limit, and none is read after
	/// it.
	/// </summary>
	[Test]
	public async Task SearchAsync_Ends_At_The_Limit_Of_Matches()
	{
		// Arrange
		ExplorerItemDtoBase[] objects = [.. ItemDtoFactory.CreateFileDtos(3)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher searcher = Substitute.For<IObjectSearcher>();

			searcher
				.CanSearch(Arg.Any<ExplorerItemDtoBase>())
				.Returns(true);

			// Each object holds more than half of the limit.
			searcher
				.SearchAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(static x => SearchResultFactory.CreateObjectSearchResult(
					x.Arg<ExplorerItemDtoBase>(),
					matchCount: int.Min(x.Arg<int>(), ContentSearchLimits.MaxMatches - 5)));

			builder.RegisterInstance(searcher);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = objects,
			Query = TextQueryFactory.CreateTextQuery()
		};

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		results.Select(static x => x.Matches.Count)
			.Should()
			.Equal(ContentSearchLimits.MaxMatches - 5, 5);
	}

	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: a cancelled search reads no further object.
	/// </summary>
	[Test]
	public async Task SearchAsync_Ends_Between_Two_Objects_Once_Cancelled()
	{
		// Arrange
		ExplorerItemDtoBase[] objects = [.. ItemDtoFactory.CreateFileDtos(2)];

		using CancellationTokenSource cancellation = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher searcher = Substitute.For<IObjectSearcher>();

			searcher
				.CanSearch(Arg.Any<ExplorerItemDtoBase>())
				.Returns(true);

			searcher
				.SearchAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(x =>
				{
					cancellation.Cancel();

					return SearchResultFactory.CreateObjectSearchResult(x.Arg<ExplorerItemDtoBase>());
				});

			builder.RegisterInstance(searcher);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = objects,
			Query = TextQueryFactory.CreateTextQuery()
		};

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, cancellation.Token)
			.ToArrayAsync();

		// Assert
		results.Select(static x => x.Item)
			.Should()
			.Equal(objects[0]);
	}

	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: an object that cannot be read does not end the search.
	/// </summary>
	[Test]
	public async Task SearchAsync_Goes_On_After_A_Failure()
	{
		// Arrange
		ExplorerItemDtoBase[] objects = [.. ItemDtoFactory.CreateFileDtos(2)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher searcher = Substitute.For<IObjectSearcher>();

			searcher
				.CanSearch(Arg.Any<ExplorerItemDtoBase>())
				.Returns(true);

			searcher
				.SearchAsync(
					objects[0],
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.ThrowsAsync(new IOException());

			searcher
				.SearchAsync(
					objects[1],
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(objects[1]));

			builder.RegisterInstance(searcher);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = objects,
			Query = TextQueryFactory.CreateTextQuery()
		};

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		results.Select(static x => x.Item)
			.Should()
			.Equal(objects);

		results.Select(static x => x.Status)
			.Should()
			.Equal(ObjectSearchStatus.Unreadable, ObjectSearchStatus.Searched);
	}
	#endregion
}
