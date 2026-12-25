using Microsoft.CodeAnalysis;

namespace DataOrganizer.Build;

/// <summary>
/// Level of a rule in a folder of the code.
/// </summary>
/// <param name="Value">The level.</param>
/// <param name="Reason">Comment of the line of the settings that gives the level, empty when no line gives it.</param>
internal sealed record RuleLevel(ReportDiagnostic Value, string Reason)
{
	#region Properties
	/// <summary>
	/// Gets what the rule does at the level.
	/// </summary>
	public RuleState State => Value switch
	{
		ReportDiagnostic.Suppress => RuleState.Off,
		ReportDiagnostic.Warn or ReportDiagnostic.Error => RuleState.On,
		_ => RuleState.Hint
	};
	#endregion
}
