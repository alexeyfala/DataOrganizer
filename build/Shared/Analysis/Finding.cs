namespace DataOrganizer.Build;

/// <summary>
/// A finding at its place, with its rule and message.
/// </summary>
internal sealed record Finding
{
	#region Properties
	/// <summary>
	/// Place of the finding: a path relative to the root of the repository, or as printed when it is no path on the
	/// disk.
	/// </summary>
	public required string File { get; init; }

	/// <summary>
	/// Id of the rule, empty when the tool gives none.
	/// </summary>
	public required string Id { get; init; }

	/// <summary>
	/// What tells the finding apart from another: its place, rule and message as printed.
	/// </summary>
	public required string Key { get; init; }

	/// <summary>
	/// Level of the finding: info, warning or error.
	/// </summary>
	public required string Level { get; init; }

	/// <summary>
	/// Line of the place, 0 when there is none.
	/// </summary>
	public required int Line { get; init; }

	/// <summary>
	/// Gets the names in the message, in their order.
	/// </summary>
	public IReadOnlyList<string> Names => [.. ReportPatterns.MessageName().Matches(Text).Select(static x => x.Value)];

	/// <summary>
	/// Gets the rule with its level, as the report shows it.
	/// </summary>
	public string Rule => $"{Id}  {Level}".Trim();

	/// <summary>
	/// Gets the message with every name hidden, which tells its kind.
	/// </summary>
	public string Template => ReportPatterns.MessageName().Replace(Text, ReportPatterns.HiddenName);

	/// <summary>
	/// Message of the finding.
	/// </summary>
	public required string Text { get; init; }
	#endregion
}
