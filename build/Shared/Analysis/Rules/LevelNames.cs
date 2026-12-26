using Microsoft.CodeAnalysis;

namespace DataOrganizer.Build;

/// <summary>
/// Names of the levels of the rules.
/// </summary>
internal static class LevelNames
{
	#region Methods
	/// <summary>
	/// Gives the level that .editorconfig or the log of the compiler names.
	/// </summary>
	/// <exception cref="InvalidDataException">No level has the name.</exception>
	public static ReportDiagnostic Parse(string name)
	{
		return name switch
		{
			"none" => ReportDiagnostic.Suppress,
			"silent" => ReportDiagnostic.Hidden,

			// The log has one name for a suggestion and a silent level.
			"suggestion" or "note" => ReportDiagnostic.Info,
			"warning" => ReportDiagnostic.Warn,
			"error" => ReportDiagnostic.Error,
			_ => throw new InvalidDataException($"Unknown level of a rule: {name}.")
		};
	}

	/// <summary>
	/// Gives the name of a level as .editorconfig writes it.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">.editorconfig has no name for the level.</exception>
	public static string Write(ReportDiagnostic level)
	{
		return level switch
		{
			ReportDiagnostic.Suppress => "none",
			ReportDiagnostic.Hidden => "silent",
			ReportDiagnostic.Info => "suggestion",
			ReportDiagnostic.Warn => "warning",
			ReportDiagnostic.Error => "error",
			_ => throw new ArgumentOutOfRangeException(nameof(level), level, "The level has no name.")
		};
	}
	#endregion
}
