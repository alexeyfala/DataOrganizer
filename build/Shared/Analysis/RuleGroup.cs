namespace DataOrganizer.Build;

/// <summary>
/// The findings of one rule, by kind of message.
/// </summary>
internal sealed record RuleGroup
{
	#region Properties
	/// <summary>
	/// Number of the findings.
	/// </summary>
	public required int Count { get; init; }

	/// <summary>
	/// Id of the rule, empty when the tool gives none.
	/// </summary>
	public required string Id { get; init; }

	/// <summary>
	/// Kinds of message, from the most frequent.
	/// </summary>
	public required IReadOnlyList<MessageKind> Kinds { get; init; }

	/// <summary>
	/// Level of the findings.
	/// </summary>
	public required string Level { get; init; }

	/// <summary>
	/// The rule with its level, as the report shows it.
	/// </summary>
	public required string Rule { get; init; }
	#endregion
}
