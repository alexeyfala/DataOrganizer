using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Place of a hidden value found by the content search.
/// </summary>
public sealed record HiddenValueRequest
{
	#region Properties
	/// <summary>
	/// Dataset that holds the value.
	/// </summary>
	public required FileDto File { get; init; }

	/// <summary>
	/// <c>True</c> when the dataset was edited after the search, so that the place may hold another value.
	/// </summary>
	public required bool IsChanged { get; init; }

	/// <inheritdoc cref="RecordMatch.Key" />
	public required string? Key { get; init; }

	/// <inheritdoc cref="RecordMatch.Position" />
	public required int Position { get; init; }
	#endregion
}
