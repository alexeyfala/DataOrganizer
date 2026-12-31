namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Match in the name or the note of a group of a dataset.
/// </summary>
public sealed record GroupMatch : ContentMatchBase
{
	#region Properties
	/// <summary>
	/// The group found.
	/// </summary>
	public required FoundGroup Group { get; init; }

	/// <summary>
	/// <c>True</c> when the name of the group matches.
	/// </summary>
	public required bool IsNameMatch { get; init; }

	/// <summary>
	/// First match in the note; <c>null</c> without one.
	/// </summary>
	public required TextMatch? NoteMatch { get; init; }
	#endregion
}
