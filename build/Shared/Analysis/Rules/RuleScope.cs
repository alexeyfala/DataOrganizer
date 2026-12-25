namespace DataOrganizer.Build;

/// <summary>
/// A folder of the code at the root of the repository; its rules may have levels of their own.
/// </summary>
/// <param name="Folder">Name of the folder.</param>
/// <param name="Target">Project or program of the folder whose build shows its rules, relative to the root.</param>
internal sealed record RuleScope(string Folder, string Target)
{
	#region Properties
	/// <summary>
	/// Gets the folders of the code, the one of the application first.
	/// </summary>
	/// <remarks>
	/// A target references no project, as the builds of several would write one log, and takes no library package with
	/// analyzers of its own, so the log has only the analyzers that the repository chooses.
	/// </remarks>
	public static IReadOnlyList<RuleScope> All { get; } =
	[
		new("src", "src/AvaloniaEdit.Localization/AvaloniaEdit.Localization.csproj"),
		new("tests", "tests/Setup.CustomActions.UnitTests/Setup.CustomActions.UnitTests.csproj"),
		new("build", "build/Development/Analysis/run-analyzers.cs")
	];
	#endregion
}
