namespace DataOrganizer.Build;

/// <summary>
/// A rule of an analyzer with its levels in the folders of the code.
/// </summary>
internal sealed record ReportedRule
{
	#region Properties
	/// <summary>
	/// Address of the documentation, empty when the rule has none.
	/// </summary>
	public required string HelpLink { get; init; }

	/// <summary>
	/// Id of the rule.
	/// </summary>
	public required string Id { get; init; }

	/// <summary>
	/// Whether the build never checks the rule, only Visual Studio and dotnet format.
	/// </summary>
	public required bool IsEditorOnly { get; init; }

	/// <summary>
	/// Levels by the name of the folder; a folder whose builds lack the analyzer is missing.
	/// </summary>
	public required IReadOnlyDictionary<string, RuleLevel> Levels { get; init; }

	/// <summary>
	/// Gets the level in the first folder that has the analyzer: the one of the application, when it does.
	/// </summary>
	public RuleLevel MainLevel => Levels[RuleScope.All.First(x => Levels.ContainsKey(x.Folder)).Folder];

	/// <summary>
	/// Title of the rule, empty when it has none.
	/// </summary>
	public required string Title { get; init; }
	#endregion
}
