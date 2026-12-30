namespace DataOrganizer.UI.Dto;

/// <summary>
/// What the search panel of a text editor looks for.
/// </summary>
internal sealed record SearchPanelQuery
{
	#region Properties
	/// <summary>
	/// Whether the case of the letters counts.
	/// </summary>
	public required bool MatchCase { get; init; }

	/// <summary>
	/// Text or regular expression to look for.
	/// </summary>
	public required string Pattern { get; init; }

	/// <summary>
	/// Whether <see cref="Pattern" /> is a regular expression.
	/// </summary>
	public required bool UseRegex { get; init; }

	/// <summary>
	/// Whether only whole words match.
	/// </summary>
	public required bool WholeWords { get; init; }
	#endregion
}
