namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Indentation of a markup line put in words for the messages of the guards.
/// </summary>
internal static class MarkupIndentation
{
	#region Methods
	/// <summary>
	/// Describes an indentation of tabs and the spaces after them, such as <c>3 tabs and 23 spaces</c>.
	/// </summary>
	public static string Describe(int tabs, int spaces = 0)
	{
		string tabsText = Count(tabs, "tab");

		return spaces == 0 ? tabsText : $"{tabsText} and {Count(spaces, "space")}";
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Puts a number before a noun, the noun in the plural unless the number is one.
	/// </summary>
	private static string Count(int number, string noun) => number == 1 ? $"1 {noun}" : $"{number} {noun}s";
	#endregion
}
