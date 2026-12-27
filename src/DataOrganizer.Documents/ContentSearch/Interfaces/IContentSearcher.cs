using DataOrganizer.Documents.ContentSearch.Constants;
using DataOrganizer.Documents.ContentSearch.Dto;
using System.Collections.Generic;
using System.Threading;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// Searches the stored contents of objects one by one.
/// </summary>
internal interface IContentSearcher
{
	#region Methods
	/// <summary>
	/// Returns the result of each object of <paramref name="request" /> in turn, until the last one, the cancellation or
	/// <see cref="ContentSearchLimits.MaxMatches" />.
	/// </summary>
	IAsyncEnumerable<ObjectSearchResult> SearchAsync(ContentSearchRequest request, CancellationToken token);
	#endregion
}
