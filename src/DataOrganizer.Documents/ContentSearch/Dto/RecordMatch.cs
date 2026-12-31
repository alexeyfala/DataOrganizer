namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Match in the key, the value or the note of a record of a dataset.
/// </summary>
public sealed record RecordMatch : ContentMatchBase
{
	#region Properties
	/// <summary>
	/// Group that holds the record; <c>null</c> outside groups.
	/// </summary>
	public required FoundGroup? Group { get; init; }

	/// <summary>
	/// <c>True</c> when the record has a value and it is hidden.
	/// </summary>
	public required bool IsHidden { get; init; }

	/// <summary>
	/// <c>True</c> when the value is a link, a hidden one too.
	/// </summary>
	public required bool IsLink { get; init; }

	/// <summary>
	/// <c>True</c> when the value matches, a hidden one too.
	/// </summary>
	public required bool IsValueMatch { get; init; }

	/// <summary>
	/// Key; <c>null</c> for a record of a value alone.
	/// </summary>
	public required string? Key { get; init; }

	/// <summary>
	/// Note of the record.
	/// </summary>
	public required string? Note { get; init; }

	/// <summary>
	/// First match in the note; <c>null</c> without one.
	/// </summary>
	public required TextMatch? NoteMatch { get; init; }

	/// <summary>
	/// Place of the record among the records as they stand, a group before its own records; counted from zero.
	/// </summary>
	public required int Position { get; init; }

	/// <summary>
	/// Value; <c>null</c> for a hidden one, which never leaves the search.
	/// </summary>
	public required string? Value { get; init; }
	#endregion
}
