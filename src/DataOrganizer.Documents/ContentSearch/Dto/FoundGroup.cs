namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Group of a dataset on the way to the matches in it.
/// </summary>
public sealed record FoundGroup
{
	#region Properties
	/// <summary>
	/// Name of the group.
	/// </summary>
	public required string? Name { get; init; }

	/// <summary>
	/// Note of the group.
	/// </summary>
	public required string? Note { get; init; }

	/// <summary>
	/// Names of the groups around this one, the outermost first, each with a separator after it; empty outside groups.
	/// </summary>
	public required string OuterPath { get; init; }

	/// <summary>
	/// Names of the groups on the way to the group and its own name.
	/// </summary>
	public string Path => OuterPath + Name;

	/// <summary>
	/// Place of the group among the records as they stand, a group before its own records; counted from zero.
	/// </summary>
	public required int Position { get; init; }
	#endregion
}
