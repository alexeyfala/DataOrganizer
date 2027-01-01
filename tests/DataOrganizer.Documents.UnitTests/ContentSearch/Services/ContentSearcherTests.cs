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
using System.Collections.Generic;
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
	/// <see cref="ContentSearcher.SearchAsync" />: only the searchers of the chosen scopes are asked, and an object of none of
	/// them gives no result.
	/// </summary>
	[TestCase(ContentSearchScopes.Files, 2)]
	[TestCase(ContentSearchScopes.Notes, 1)]
	[TestCase(ContentSearchScopes.Files | ContentSearchScopes.Notes, 3)]
	[TestCase(ContentSearchScopes.Datasets, null)]
	public async Task SearchAsync_Asks_Only_The_Chosen_Scopes(ContentSearchScopes scopes, int? matchCount)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher files = Substitute.For<IObjectSearcher>();

			IObjectSearcher notes = Substitute.For<IObjectSearcher>();

			files
				.Scope
				.Returns(ContentSearchScopes.Files);

			files
				.CanSearch(file)
				.Returns(true);

			files
				.SearchAsync(
					file,
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(file, matchCount: 2));

			notes
				.Scope
				.Returns(ContentSearchScopes.Notes);

			notes
				.CanSearch(file)
				.Returns(true);

			notes
				.SearchAsync(
					file,
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(file, matchCount: 1));

			builder.RegisterInstance(files);

			builder.RegisterInstance(notes);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = [file],
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = scopes
		};

		int[] expected = matchCount is { } count ? [count] : [];

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		results.Select(static x => x.Matches.Count)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: each object goes to the searcher of its kind, in the order of the request;
	/// an object of no searcher is left out, and the search goes on after it.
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
				.CanSearch(Arg.Is<ExplorerItemDtoBase>(x => x == objects[1] || x == objects[3]))
				.Returns(true);

			even
				.SearchAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					TextQueryFactory.CreateTextQuery(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(static x => SearchResultFactory.CreateObjectSearchResult(x.Arg<ExplorerItemDtoBase>(), matchCount: 1));

			odd
				.CanSearch(objects[2])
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
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files
		};

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		results.Select(static x => x.Item)
			.Should()
			.Equal(objects[1], objects[2], objects[3]);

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
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files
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
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files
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
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files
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

	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: the scopes of an object give one result, the match in its note first, whatever
	/// the order of the searchers; one scope closed or unreadable makes the object so.
	/// </summary>
	[TestCase(ObjectSearchStatus.Searched, ObjectSearchStatus.Searched, ObjectSearchStatus.Searched)]
	[TestCase(ObjectSearchStatus.Closed, ObjectSearchStatus.Searched, ObjectSearchStatus.Closed)]
	[TestCase(ObjectSearchStatus.Searched, ObjectSearchStatus.Closed, ObjectSearchStatus.Closed)]
	[TestCase(ObjectSearchStatus.Searched, ObjectSearchStatus.Unreadable, ObjectSearchStatus.Unreadable)]
	public async Task SearchAsync_Joins_The_Scopes_Of_An_Object(
		ObjectSearchStatus noteStatus,
		ObjectSearchStatus contentsStatus,
		ObjectSearchStatus expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		ObjectNoteMatch noteMatch = new(SearchResultFactory.CreateTextMatch());

		TextMatch textMatch = SearchResultFactory.CreateTextMatch(lineNumber: 2);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher files = Substitute.For<IObjectSearcher>();

			IObjectSearcher notes = Substitute.For<IObjectSearcher>();

			files
				.Scope
				.Returns(ContentSearchScopes.Files);

			files
				.CanSearch(file)
				.Returns(true);

			files
				.SearchAsync(
					file,
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(file, status: contentsStatus, matches: [textMatch]));

			notes
				.Scope
				.Returns(ContentSearchScopes.Notes);

			notes
				.CanSearch(file)
				.Returns(true);

			notes
				.SearchAsync(
					file,
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(file, status: noteStatus, matches: [noteMatch]));

			builder.RegisterInstance(files);

			builder.RegisterInstance(notes);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = [file],
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files | ContentSearchScopes.Notes
		};

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		results.SelectMany(static x => x.Matches)
			.Should()
			.Equal(noteMatch, textMatch);

		results.Select(static x => x.Status)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="ContentSearcher.SearchAsync" />: a match in the note of an object counts towards the limit of its contents, and
	/// contents left no match are not read.
	/// </summary>
	[TestCase(1, ContentSearchLimits.MaxMatches - 1)]
	[TestCase(ContentSearchLimits.MaxMatches, null)]
	public async Task SearchAsync_Leaves_The_Contents_What_The_Note_Left_Of_The_Limit(int noteMatchCount, int? expectedLimit)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		List<int> limits = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IObjectSearcher files = Substitute.For<IObjectSearcher>();

			IObjectSearcher notes = Substitute.For<IObjectSearcher>();

			files
				.Scope
				.Returns(ContentSearchScopes.Files);

			files
				.CanSearch(file)
				.Returns(true);

			files
				.SearchAsync(
					file,
					Arg.Any<TextQuery>(),
					Arg.Do<int>(limits.Add),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(file));

			notes
				.Scope
				.Returns(ContentSearchScopes.Notes);

			notes
				.CanSearch(file)
				.Returns(true);

			notes
				.SearchAsync(
					file,
					Arg.Any<TextQuery>(),
					Arg.Any<int>(),
					Arg.Any<CancellationToken>())
				.Returns(SearchResultFactory.CreateObjectSearchResult(file, matchCount: noteMatchCount));

			builder.RegisterInstance(files);

			builder.RegisterInstance(notes);
		});

		ContentSearcher sut = mock.Create<ContentSearcher>();

		ContentSearchRequest request = new()
		{
			Objects = [file],
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files | ContentSearchScopes.Notes
		};

		int[] expected = expectedLimit is { } limit ? [limit] : [];

		// Act
		ObjectSearchResult[] results = await sut
			.SearchAsync(request, CancellationToken.None)
			.ToArrayAsync();

		// Assert
		limits
			.Should()
			.Equal(expected);

		results.Select(static x => x.Matches.Count)
			.Should()
			.Equal(noteMatchCount);
	}
	#endregion
}
