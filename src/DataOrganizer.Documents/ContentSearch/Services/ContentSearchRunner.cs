using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Constants;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Extensions;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <inheritdoc cref="IContentSearchRunner" />
internal sealed class ContentSearchRunner : IAsyncDisposable, IContentSearchRunner
{
	#region Data
	/// <summary>
	/// Pause between two reports of a running search.
	/// </summary>
	internal static readonly TimeSpan ReportInterval = TimeSpan.FromMilliseconds(100);

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="IContentSearcher" />
	private readonly IContentSearcher _searcher;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// Cancels the search started last; <c>null</c> once it has ended or is cancelled. Whoever takes the source out
	/// disposes it: the container disposes the runner off the UI thread, while the search may be ending on it.
	/// </summary>
	private CancellationTokenSource? _cancellation;

	/// <summary>
	/// The search started last.
	/// </summary>
	private Task _running = Task.CompletedTask;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ContentSearchRunner" /> class.
	/// </summary>
	public ContentSearchRunner(
		IContentSearcher searcher,
		IDispatcherAccessor dispatcher,
		ILogger logger,
		IMessenger messenger,
		TimeProvider timeProvider)
	{
		_dispatcher = dispatcher;

		_logger = logger;

		_messenger = messenger;

		_searcher = searcher;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Cancel() => Cancel(Interlocked.Exchange(ref _cancellation, null));

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		Cancel();

		// The database closes after the runner, so the search must no longer read it. A failure of the search is reported to
		// the caller that started it.
		await _running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
	}

	/// <inheritdoc />
	public Task RunAsync(ContentSearchRequest request, Action<ContentSearchReport> report)
	{
		CancellationTokenSource cancellation = new();

		Cancel(Interlocked.Exchange(ref _cancellation, cancellation));

		return _running = RunAfterAsync(
			_running,
			request,
			report,
			cancellation);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Cancels and disposes a source taken out of <see cref="_cancellation" />.
	/// </summary>
	private static void Cancel(CancellationTokenSource? cancellation)
	{
		cancellation?.Cancel();

		// Stryker disable once Statement : no test sees whether a source is disposed
		cancellation?.Dispose();
	}

	/// <summary>
	/// Hands <paramref name="results" /> over on the UI thread, where a search is cancelled too: a cancelled one reports
	/// nothing more.
	/// </summary>
	private Task ReportAsync(
		List<ObjectSearchResult> results,
		ContentSearchState state,
		Action<ContentSearchReport> report,
		CancellationToken token)
	{
		return _dispatcher.PostAsync(() =>
		{
			if (token.IsCancellationRequested)
			{
				return;
			}

			report(new()
			{
				Results = results,
				State = state
			});
		});
	}

	/// <summary>
	/// Runs a search once the <paramref name="previous" /> one has ended.
	/// </summary>
	private async Task RunAfterAsync(
		Task previous,
		ContentSearchRequest request,
		Action<ContentSearchReport> report,
		CancellationTokenSource cancellation)
	{
		CancellationToken token = cancellation.Token;

		try
		{
			await previous.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);

			// Stryker disable once Boolean : the branch only writes to the log
			if (!await _messenger
				.FlushEditorsAsync()
				.ConfigureAwait(true))
			{
				_logger.LogWarning("The content search reads contents without the last changes: an editor failed to persist them");
			}

			// The database answers synchronously, so the search takes a thread of its own.
			await Task
				.Run(() => SearchAsync(request, report, token))
				.ConfigureAwait(true);
		}
		// Stryker disable once Block,Equality,Statement : no test sees whether a source is disposed
		finally
		{
			if (Interlocked.CompareExchange(ref _cancellation, null, cancellation) == cancellation)
			{
				cancellation.Dispose();
			}
		}
	}

	/// <summary>
	/// Searches the contents and reports the results in portions, the last one with the end of the search.
	/// </summary>
	private async Task SearchAsync(
		ContentSearchRequest request,
		Action<ContentSearchReport> report,
		CancellationToken token)
	{
		List<ObjectSearchResult> results = [];

		int matches = 0;

		long reportedAt = _timeProvider.GetTimestamp();

		await foreach (ObjectSearchResult result in _searcher
			.SearchAsync(request, token)
			.ConfigureAwait(false))
		{
			results.Add(result);

			matches += result.Matches.Count;

			if (_timeProvider.GetElapsedTime(reportedAt) < ReportInterval)
			{
				continue;
			}

			await ReportAsync(
				results,
				ContentSearchState.Running,
				report,
				token).ConfigureAwait(false);

			results = [];

			reportedAt = _timeProvider.GetTimestamp();
		}

		await ReportAsync(
			results,
			matches < ContentSearchLimits.MaxMatches ? ContentSearchState.Completed : ContentSearchState.LimitReached,
			report,
			token).ConfigureAwait(false);
	}
	#endregion
}
