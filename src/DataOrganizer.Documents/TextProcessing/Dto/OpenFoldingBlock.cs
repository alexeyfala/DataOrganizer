namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Block of a text that is still open while the lines are read upwards to find the blocks that fold.
/// </summary>
internal readonly record struct OpenFoldingBlock
{
	#region Properties
	/// <summary>
	/// Line before which the block of a less indented line above ends.
	/// </summary>
	public required int EndAbove { get; init; }

	/// <summary>
	/// Indentation of the lines of the block; lower than that of any line for an end marker.
	/// </summary>
	public required int Indent { get; init; }

	/// <summary>
	/// Line of the end marker of a marked block.
	/// </summary>
	public required int Line { get; init; }
	#endregion
}
