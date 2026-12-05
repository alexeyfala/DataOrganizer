using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// The comma-separated lists of names in the settings of XAML Styler and the DOS wildcards in them.
/// </summary>
internal static class XamlStylerNameList
{
	#region Methods
	/// <summary>
	/// Tells whether a name matches a DOS wildcard: <c>*</c> for any run of characters, <c>?</c> for one character.
	/// </summary>
	public static bool IsMatch(string pattern, string name)
	{
		string expression = Regex
			.Escape(pattern)
			.Replace(@"\*", ".*", StringComparison.Ordinal)
			.Replace(@"\?", ".", StringComparison.Ordinal);

		return Regex.IsMatch(name, $"^{expression}$");
	}

	/// <summary>
	/// Splits a comma-separated list into its names, the blank ones left out.
	/// </summary>
	public static string[] Split(string list) => [.. list.Split(',').Select(static x => x.Trim()).Where(static x => x.Length > 0)];
	#endregion
}
