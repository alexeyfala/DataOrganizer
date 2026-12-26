using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

/// <summary>
/// Names of the analyzers, told by the letters of the ids of their rules.
/// </summary>
internal static partial class AnalyzerNames
{
	#region Methods
	/// <summary>
	/// Gives the name of the analyzer of a rule; the letters of the id when they are new.
	/// </summary>
	public static string Find(string ruleId)
	{
		return LettersRegex().Match(ruleId).Value switch
		{
			"CA" => ".NET analyzers (CA)",
			"IDE" or "JSON" or "RE" => "Code style (IDE, JSON, RE)",
			"IL" => "Trimming and AOT (IL)",
			"NUnit" => "NUnit",
			"RCS" or "ROS" => "Roslynator (RCS, ROS)",
			"RS" => "Banned API (RS)",
			"SA" or "SX" => "StyleCop (SA, SX)",
			"SS" => "SharpSource (SS)",
			"SYSLIB" => "Source generators of .NET (SYSLIB)",
			"VSTHRD" => "Threading (VSTHRD)",
			string letters => letters
		};
	}
	#endregion

	#region Helpers
	/// <summary>
	/// The letters at the start of an id.
	/// </summary>
	[GeneratedRegex("^[A-Za-z]+")]
	private static partial Regex LettersRegex();
	#endregion
}
