using DataOrganizer.Documents.TextProcessing.Dto;

namespace DataOrganizer.Documents.Editor.Dto;

/// <summary>
/// Record or group to show in a dataset.
/// </summary>
public sealed record RecordTarget : EditorTargetBase
{
	#region Properties
	/// <summary>
	/// <c>True</c> for a group.
	/// </summary>
	public required bool IsGroup { get; init; }

	/// <summary>
	/// Name of the group or key of the record; <c>null</c> for a record of a value alone.
	/// </summary>
	public required string? Name { get; init; }

	/// <summary>
	/// Start of the match in the note of the record, to open the note at; <c>null</c> when the note is not asked for.
	/// </summary>
	public required int? NoteOffset { get; init; }

	/// <summary>
	/// Place among the records as they stood, a group before its own records; counted from zero.
	/// </summary>
	public required int Position { get; init; }

	/// <summary>
	/// Query that the record matches; <c>null</c> for a group that only holds the matches.
	/// </summary>
	public required TextQuery? Query { get; init; }
	#endregion
}
