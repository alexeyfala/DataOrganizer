namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A place of a markup file that breaks a rule of XAML Styler: its line and what the rule expects there.
/// </summary>
/// <param name="Line">Line of the place, counted from 1.</param>
/// <param name="Expected">What the rule expects at the place.</param>
internal sealed record MarkupViolation(int Line, string Expected)
{
	#region Methods
	/// <summary>
	/// Describes the violation in a file as <c>path:line expected</c>.
	/// </summary>
	public string Describe(string filePath) => $"{filePath}:{Line} {Expected}";
	#endregion
}
