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
	/// Searchers of the kinds of objects.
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

		_searchers = [.. searchers];
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async IAsyncEnumerable<ObjectSearchResult> SearchAsync(ContentSearchRequest request, [EnumeratorCancellation] CancellationToken token)
	{
		int matchesLeft = ContentSearchLimits.MaxMatches;

		foreach (ExplorerItemDtoBase item in request.Objects)
		{
			foreach (IObjectSearcher searcher in _searchers.Where(x => x.CanSearch(item)))
			{
				if (token.IsCancellationRequested || matchesLeft == 0)
				{
					yield break;
				}

				ObjectSearchResult result = await SearchObjectAsync(
					searcher,
					item,
					request.Query,
					matchesLeft,
					token).ConfigureAwait(false);

				if (result.Status == ObjectSearchStatus.Unreadable)
				{
					_logger.LogWarning($@"The content search could not read object ""{item.Id}""");
				}

				matchesLeft -= result.Matches.Count;

				yield return result;
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Searches one object; a failure goes to the log and does not end the search.
	/// </summary>
	private async Task<ObjectSearchResult> SearchObjectAsync(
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
