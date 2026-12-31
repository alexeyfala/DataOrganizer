using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Hierarchy.Dto;
using System.Collections.Generic;

namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Outcome of the search in one object.
/// </summary>
public sealed record ObjectSearchResult
{
	#region Properties
	/// <summary>
	/// The object looked at.
	/// </summary>
	public required ExplorerItemDtoBase Item { get; init; }

	/// <summary>
	/// Matches in the order of the contents.
	/// </summary>
	public IReadOnlyList<ContentMatchBase> Matches { get; init; } = [];

	/// <inheritdoc cref="ObjectSearchStatus" />
	public required ObjectSearchStatus Status { get; init; }
	#endregion
}
