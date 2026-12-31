using DataOrganizer.Documents.TextProcessing.Dto;

namespace DataOrganizer.Documents.Editor.Dto;

/// <summary>
/// Match to show in the text of a file.
/// </summary>
public sealed record TextTarget : EditorTargetBase
{
	#region Properties
	/// <summary>
	/// Start of the match in the text it was found in.
	/// </summary>
	public required int Offset { get; init; }

	/// <summary>
	/// Query of the match.
	/// </summary>
	public required TextQuery Query { get; init; }
	#endregion
}
