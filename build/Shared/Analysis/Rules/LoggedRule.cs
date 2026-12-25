using Microsoft.CodeAnalysis;

namespace DataOrganizer.Build;

/// <summary>
/// A rule of an analyzer as the log of the compiler describes it.
/// </summary>
internal sealed record LoggedRule
{
	#region Properties
	/// <summary>
	/// Category of the rule.
	/// </summary>
	public required string Category { get; init; }

	/// <summary>
	/// Address of the documentation, empty when the rule has none.
	/// </summary>
	public required string HelpLink { get; init; }

	/// <summary>
	/// Id of the rule.
	/// </summary>
	public required string Id { get; init; }

	/// <summary>
	/// Whether settings can change the level of the rule.
	/// </summary>
	public required bool IsConfigurable { get; init; }

	/// <summary>
	/// Whether the package of the rule has it on.
	/// </summary>
	public required bool IsOnByDefault { get; init; }

	/// <summary>
	/// Level of the rule.
	/// </summary>
	public required ReportDiagnostic Level { get; init; }

	/// <summary>
	/// Title of the rule, empty when it has none.
	/// </summary>
	public required string Title { get; init; }
	#endregion
}
