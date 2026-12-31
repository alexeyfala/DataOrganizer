using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using System.Collections.Generic;

namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// What to search and where.
/// </summary>
public sealed record ContentSearchRequest
{
	#region Properties
	/// <summary>
	/// Objects to look into, in the order of the results.
	/// </summary>
	public required IReadOnlyList<ExplorerItemDtoBase> Objects { get; init; }

	/// <summary>
	/// Text to find and the rules it is compared by.
	/// </summary>
	public required TextQuery Query { get; init; }

	/// <summary>
	/// What to look into in each object.
	/// </summary>
	public required ContentSearchScopes Scopes { get; init; }
	#endregion
}
