using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// Searches one scope of the contents of objects.
/// </summary>
internal interface IObjectSearcher
{
	#region Properties
	/// <summary>
	/// What the searcher looks into, a single flag.
	/// </summary>
	ContentSearchScopes Scope { get; }
	#endregion

	#region Methods
	/// <summary>
	/// <c>True</c> for an object of the kind this searcher reads.
	/// </summary>
	bool CanSearch(ExplorerItemDtoBase item);

	/// <summary>
	/// Finds up to <paramref name="limit" /> matches in the stored contents of <paramref name="item" />; a cancelled search
	/// ends early with the matches found so far.
	/// </summary>
	Task<ObjectSearchResult> SearchAsync(
		ExplorerItemDtoBase item,
		TextQuery query,
		int limit,
		CancellationToken token);
	#endregion
}
