namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Match in a line of a text, with the piece of the line around it.
/// </summary>
public sealed record TextMatch : ContentMatchBase
{
	#region Properties
	/// <summary>
	/// Number of the line, counted from one.
	/// </summary>
	public required int LineNumber { get; init; }

	/// <summary>
	/// Length of the match.
	/// </summary>
	public required int MatchLength { get; init; }

	/// <summary>
	/// Start of the match in <see cref="Piece" />.
	/// </summary>
	public required int MatchStart { get; init; }

	/// <summary>
	/// Start of the match in the whole text.
	/// </summary>
	public required int Offset { get; init; }

	/// <summary>
	/// Piece of the line that holds the match, with an ellipsis for the text left out on either side.
	/// </summary>
	public required string Piece { get; init; }
	#endregion
}
