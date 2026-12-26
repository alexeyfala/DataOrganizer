using Microsoft.CodeAnalysis;

namespace DataOrganizer.Build;

/// <summary>
/// A line of the settings that gives a rule its level.
/// </summary>
internal sealed record RuleSetting
{
	#region Properties
	/// <summary>
	/// Comment above the group of the line, on one line.
	/// </summary>
	public required string Comment { get; init; }

	/// <summary>
	/// Id of the rule.
	/// </summary>
	public required string Id { get; init; }

	/// <summary>
	/// Level that the line gives.
	/// </summary>
	public required ReportDiagnostic Level { get; init; }
	#endregion
}
