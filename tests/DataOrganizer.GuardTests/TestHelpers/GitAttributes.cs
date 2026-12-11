using DataOrganizer.TestSupport.Guards;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.TestHelpers;

/// <summary>
/// The line endings .gitattributes checks the files of the repository out with.
/// </summary>
internal static partial class GitAttributes
{
	#region Methods
	/// <summary>
	/// Reads the line ending of each file pattern that sets one, such as "*" with "crlf" and "*.sh" with "lf".
	/// </summary>
	public static Dictionary<string, string> ReadLineEndings()
	{
		return RepositoryFiles
			.ReadLines(".gitattributes")
			.Select(static x => EolAttributeRegex().Match(x))
			.Where(static x => x.Success)
			.ToDictionary(static x => x.Groups["pattern"].Value, static x => x.Groups["eol"].Value);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a line of .gitattributes that sets the line ending of a file pattern.
	/// </summary>
	[GeneratedRegex(@"^(?<pattern>\S+)\s.*\beol=(?<eol>crlf|lf)$")]
	private static partial Regex EolAttributeRegex();
	#endregion
}
