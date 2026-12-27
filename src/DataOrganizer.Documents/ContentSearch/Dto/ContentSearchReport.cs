using DataOrganizer.Documents.ContentSearch.Enums;
using System.Collections.Generic;

namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Portion of the results of a running search.
/// </summary>
public sealed record ContentSearchReport
{
	#region Properties
	/// <summary>
	/// Results of the objects looked at since the last report.
	/// </summary>
	public required IReadOnlyList<ObjectSearchResult> Results { get; init; }

	/// <summary>
	/// <see cref="ContentSearchState.Running" /> in every report but the last one.
	/// </summary>
	public required ContentSearchState State { get; init; }
	#endregion
}
