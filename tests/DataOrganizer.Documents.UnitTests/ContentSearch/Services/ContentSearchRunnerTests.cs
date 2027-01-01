using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Constants;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Services;

/// <summary>
/// Tests of <see cref="ContentSearchRunner" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchRunnerTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearchRunner.Cancel" />: what a search finds after its cancellation is not reported.
	/// </summary>
	[Test]
	public async Task Cancel_Ends_The_Reports()
	{
		// Arrange
		List<ContentSearchReport> reports = [];

		TaskCompletionSource started = new();

		TaskCompletionSource released = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(_ => EnumerateOnceReleasedAsync(started, released));

			builder.RegisterInstance(searcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		Task search = sut.RunAsync(CreateRequest(), reports.Add);

		await started
			.Task
			.WithHangLimitAsync();

		// Act
		sut.Cancel();

		released.SetResult();

		await search.WithHangLimitAsync();

		// Assert
		reports
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.DisposeAsync" />: a search that has ended leaves nothing to cancel.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Accepts_A_Search_That_Has_Ended()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(static _ => AsyncEnumerable.Empty<ObjectSearchResult>());

			builder.RegisterInstance(searcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		await sut
			.RunAsync(CreateRequest(), static _ => { })
			.WithHangLimitAsync();

		// Act
		Func<Task> act = () => sut
			.DisposeAsync()
			.AsTask();

		// Assert
		await act
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.DisposeAsync" />: the running search is cancelled, and the wait lasts until it has
	/// ended.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Waits_For_The_End_Of_The_Search()
	{
		// Arrange
		CancellationToken token = default;

		TaskCompletionSource started = new();

		TaskCompletionSource released = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<CancellationToken>(x => token = x))
				.Returns(_ => EnumerateOnceReleasedAsync(started, released));

			builder.RegisterInstance(searcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		_ = sut.RunAsync(CreateRequest(), static _ => { });

		await started
			.Task
			.WithHangLimitAsync();

		// Act
		Task disposal = sut
			.DisposeAsync()
			.AsTask();

		bool isDisposedAtOnce = disposal.IsCompleted;

		released.SetResult();

		await disposal.WithHangLimitAsync();

		// Assert
		isDisposedAtOnce
			.Should()
			.BeFalse();

		token.IsCancellationRequested
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.RunAsync" />: a new search runs after one that has failed.
	/// </summary>
	[Test]
	public async Task RunAsync_Goes_On_After_A_Failed_Search()
	{
		// Arrange
		List<ContentSearchReport> reports = [];

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(
					static _ => throw new InvalidOperationException(),
					static _ => AsyncEnumerable.Empty<ObjectSearchResult>());

			builder.RegisterInstance(searcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		Func<Task> failed = () => sut
			.RunAsync(CreateRequest(), reports.Add)
			.WithHangLimitAsync();

		await failed
			.Should()
			.ThrowExactlyAsync<InvalidOperationException>();

		// Act
		await sut
			.RunAsync(CreateRequest(), reports.Add)
			.WithHangLimitAsync();

		// Assert
		reports.Select(static x => x.State)
			.Should()
			.Equal(ContentSearchState.Completed);
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.RunAsync" />: the results come in portions, one for each pause, and the last one tells
	/// the end.
	/// </summary>
	[Test]
	public async Task RunAsync_Reports_In_Portions()
	{
		// Arrange
		ObjectSearchResult[] results = [.. Enumerable.Range(0, 3).Select(static _ => SearchResultFactory.CreateObjectSearchResult())];

		List<ContentSearchReport> reports = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new();

			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			// The pause between two reports runs out with the second object.
			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(_ => results
					.ToAsyncEnumerable()
					.Select((x, index) =>
					{
						if (index == 1)
						{
							time.Advance(ContentSearchRunner.ReportInterval);
						}

						return x;
					}));

			builder.RegisterInstance(searcher);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		// Act
		await sut
			.RunAsync(CreateRequest(), reports.Add)
			.WithHangLimitAsync();

		// Assert
		reports.Select(static x => x.State)
			.Should()
			.Equal(ContentSearchState.Running, ContentSearchState.Completed);

		reports[0].Results
			.Should()
			.Equal(results[0], results[1]);

		reports[1].Results
			.Should()
			.Equal(results[2]);
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.RunAsync" />: the end at the limit of matches is told apart from the end of the
	/// objects.
	/// </summary>
	[Test]
	public async Task RunAsync_Reports_The_Limit()
	{
		// Arrange
		List<ContentSearchReport> reports = [];

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			ObjectSearchResult[] results =
			[
				SearchResultFactory.CreateObjectSearchResult(matchCount: 1),
				SearchResultFactory.CreateObjectSearchResult(matchCount: ContentSearchLimits.MaxMatches - 1)
			];

			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(_ => results.ToAsyncEnumerable());

			builder.RegisterInstance(searcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		// Act
		await sut
			.RunAsync(CreateRequest(), reports.Add)
			.WithHangLimitAsync();

		// Assert
		reports.Select(static x => x.State)
			.Should()
			.Equal(ContentSearchState.LimitReached);
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.RunAsync" />: the open editors save their changes before the contents are read, and an
	/// editor that fails to does not call the search off.
	/// </summary>
	[Test]
	public async Task RunAsync_Saves_The_Open_Editors_First([Values] bool isSaved)
	{
		// Arrange
		List<string> steps = [];

		StrongReferenceMessenger messenger = new();

		messenger.Register<FlushEditorsMessage>(this, (_, message) =>
		{
			steps.Add("save");

			message.Reply(Task.FromResult(isSaved));
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearcher searcher = Substitute.For<IContentSearcher>();

			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(_ =>
				{
					steps.Add("search");

					return AsyncEnumerable.Empty<ObjectSearchResult>();
				});

			builder.RegisterInstance(searcher);

			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		// Act
		await sut
			.RunAsync(CreateRequest(), static _ => { })
			.WithHangLimitAsync();

		// Assert
		steps
			.Should()
			.Equal("save", "search");
	}

	/// <summary>
	/// <see cref="ContentSearchRunner.RunAsync" />: a new search cancels the running one and begins once that one has ended;
	/// only the new one reports.
	/// </summary>
	[Test]
	public async Task RunAsync_Waits_For_The_End_Of_The_Previous_Search()
	{
		// Arrange
		List<ContentSearchReport> previousReports = [];

		List<ContentSearchReport> reports = [];

		TaskCompletionSource started = new();

		TaskCompletionSource released = new();

		IContentSearcher searcher = Substitute.For<IContentSearcher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			searcher
				.SearchAsync(Arg.Any<ContentSearchRequest>(), Arg.Any<CancellationToken>())
				.Returns(
					_ => EnumerateOnceReleasedAsync(started, released),
					static _ => AsyncEnumerable.Empty<ObjectSearchResult>());

			builder.RegisterInstance(searcher);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();

			builder
				.RegisterType<ContentSearchRunner>()
				.ExternallyOwned();
		});

		ContentSearchRunner sut = mock.Create<ContentSearchRunner>();

		Task previous = sut.RunAsync(CreateRequest(), previousReports.Add);

		await started
			.Task
			.WithHangLimitAsync();

		// Act
		Task search = sut.RunAsync(CreateRequest(), reports.Add);

		int startedSearches = searcher
			.ReceivedCalls()
			.Count();

		released.SetResult();

		await search.WithHangLimitAsync();

		// Assert
		startedSearches
			.Should()
			.Be(1);

		previous.IsCompletedSuccessfully
			.Should()
			.BeTrue();

		previousReports
			.Should()
			.BeEmpty();

		reports.Select(static x => x.State)
			.Should()
			.Equal(ContentSearchState.Completed);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a request that no test looks into.
	/// </summary>
	private static ContentSearchRequest CreateRequest()
	{
		return new()
		{
			Objects = [],
			Query = TextQueryFactory.CreateTextQuery(),
			Scopes = ContentSearchScopes.Files
		};
	}

	/// <summary>
	/// Completes <paramref name="started" />, then gives one result once <paramref name="released" /> is completed.
	/// </summary>
	private static async IAsyncEnumerable<ObjectSearchResult> EnumerateOnceReleasedAsync(TaskCompletionSource started, TaskCompletionSource released)
	{
		started.SetResult();

		await released
			.Task
			.ConfigureAwait(false);

		yield return SearchResultFactory.CreateObjectSearchResult();
	}
	#endregion
}
