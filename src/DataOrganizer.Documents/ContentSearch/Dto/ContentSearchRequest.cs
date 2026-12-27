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
	/// Text to find; not empty.
	/// </summary>
	public required string Query { get; init; }
	#endregion
}
