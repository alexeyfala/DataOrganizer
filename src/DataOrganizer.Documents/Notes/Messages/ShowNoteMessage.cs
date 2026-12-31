using System;

namespace DataOrganizer.Documents.Notes.Messages;

/// <summary>
/// Notification raised to show an object in the tree and to open its note at a piece of it.
/// </summary>
public sealed record ShowNoteMessage
{
	#region Properties
	/// <summary>
	/// Id of the object.
	/// </summary>
	public required Guid ItemId { get; init; }

	/// <summary>
	/// Length of the piece.
	/// </summary>
	public required int Length { get; init; }

	/// <summary>
	/// Start of the piece in the note.
	/// </summary>
	public required int Start { get; init; }
	#endregion
}
