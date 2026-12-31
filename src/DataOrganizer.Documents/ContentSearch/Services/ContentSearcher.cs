using DataOrganizer.Documents.ContentSearch.Constants;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Shared.Extensions;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <inheritdoc cref="IContentSearcher" />
internal sealed class ContentSearcher : IContentSearcher
{
	#region Data
	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <summary>
	/// Searchers in the order of their matches in an object.
	/// </summary>
	private readonly IObjectSearcher[] _searchers;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ContentSearcher" /> class.
	/// </summary>
	public ContentSearcher(IEnumerable<IObjectSearcher> searchers, ILogger logger)
	{
		_logger = logger;

		// The note of an object comes before its contents: after them it would look like the note of the last record of a dataset.
		_searchers = [.. searchers.OrderByDescending(static x => x.Scope == ContentSearchScopes.Notes)];
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async IAsyncEnumerable<ObjectSearchResult> SearchAsync(ContentSearchRequest request, [EnumeratorCancellation] CancellationToken token)
	{
		int matchesLeft = ContentSearchLimits.MaxMatches;

		foreach (ExplorerItemDtoBase item in request.Objects)
		{
			if (token.IsCancellationRequested || matchesLeft == 0)
			{
				yield break;
			}

			if (await SearchObjectAsync(item, request, matchesLeft, token).ConfigureAwait(false) is not { } result)
			{
				continue;
			}

			if (result.Status == ObjectSearchStatus.Unreadable)
			{
				_logger.LogWarning($@"The content search could not read object ""{item.Id}""");
			}

			matchesLeft -= result.Matches.Count;

			yield return result;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Joins the results of two scopes of one object; one scope closed or unreadable makes the object so.
	/// </summary>
	private static ObjectSearchResult Merge(ObjectSearchResult first, ObjectSearchResult second)
	{
		return first with
		{
			Matches = [.. first.Matches, .. second.Matches],
			Status = first.Status == ObjectSearchStatus.Searched ? second.Status : first.Status
		};
	}

	/// <summary>
	/// Searches the scopes of <paramref name="request" /> in one object, up to <paramref name="limit" /> matches; <c>null</c>
	/// when the object has none of them.
	/// </summary>
	private async Task<ObjectSearchResult?> SearchObjectAsync(
		ExplorerItemDtoBase item,
		ContentSearchRequest request,
		int limit,
		CancellationToken token)
	{
		ObjectSearchResult? found = null;

		foreach (IObjectSearcher searcher in _searchers.Where(x => request.Scopes.HasFlag(x.Scope) && x.CanSearch(item)))
		{
			int left = limit - (found?.Matches.Count ?? 0);

			if (token.IsCancellationRequested || left == 0)
			{
				break;
			}

			ObjectSearchResult result = await SearchScopeAsync(
				searcher,
				item,
				request.Query,
				left,
				token).ConfigureAwait(false);

			found = found is null ? result : Merge(found, result);
		}

		return found;
	}

	/// <summary>
	/// Searches one scope of an object; a failure goes to the log and does not end the search.
	/// </summary>
	private async Task<ObjectSearchResult> SearchScopeAsync(
		IObjectSearcher searcher,
		ExplorerItemDtoBase item,
		TextQuery query,
		int limit,
		CancellationToken token)
	{
		try
		{
			return await searcher
				.SearchAsync(item, query, limit, token)
				.ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return new()
			{
				Item = item,
				Status = ObjectSearchStatus.Unreadable
			};
		}
	}
	#endregion
}
