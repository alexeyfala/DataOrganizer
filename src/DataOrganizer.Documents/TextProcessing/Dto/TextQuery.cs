namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Text to find and the rules it is compared by.
/// </summary>
public sealed record TextQuery
{
	#region Properties
	/// <summary>
	/// <c>True</c> to tell upper case from lower case.
	/// </summary>
	public bool MatchCase { get; init; }

	/// <summary>
	/// Text to find; not empty.
	/// </summary>
	public required string Text { get; init; }

	/// <summary>
	/// <c>True</c> to leave out the matches that begin or end inside a word.
	/// </summary>
	public bool WholeWord { get; init; }
	#endregion
}
