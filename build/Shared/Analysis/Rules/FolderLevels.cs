using Microsoft.CodeAnalysis;
using System.Collections.Immutable;

namespace DataOrganizer.Build;

/// <summary>
/// The levels that the settings of the repository give the rules in a folder of the code.
/// </summary>
internal sealed class FolderLevels
{
	#region Data
	/// <summary>
	/// Levels of the rules with a line of their own, by id.
	/// </summary>
	private readonly ImmutableDictionary<string, ReportDiagnostic> _ownLevels;

	/// <summary>
	/// Values of the other settings by their names, the lines of the categories among them.
	/// </summary>
	private readonly ImmutableDictionary<string, string> _settings;
	#endregion

	#region Constructors
	/// <summary>
	/// Reads the levels for the folder.
	/// </summary>
	/// <param name="folder">Name of the folder at the root of the repository.</param>
	public FolderLevels(string folder)
	{
		AnalyzerConfig[] files = [.. RuleSettings.Files.Select(static x => AnalyzerConfig.Parse(File.ReadAllText(x), x))];

		AnalyzerConfigSet settings = AnalyzerConfigSet.Create(files);

		AnalyzerConfigOptionsResult options = settings.GetOptionsForSourcePath(Path.Combine(RepositoryPaths.Root, folder, "Any.cs"));

		// A line for the path of a file wins over a global one.
		_ownLevels = settings
			.GlobalConfigOptions
			.TreeOptions
			.SetItems(options.TreeOptions);

		_settings = options.AnalyzerOptions;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Gives the level of a rule: by its own line, else by the line of its category, else the one of the log.
	/// </summary>
	/// <remarks>
	/// The log shows some rules of the code style as a note, whatever their category sets.
	/// </remarks>
	public ReportDiagnostic Resolve(LoggedRule rule)
	{
		if (!rule.IsConfigurable)
		{
			return rule.Level;
		}

		if (_ownLevels.TryGetValue(rule.Id, out ReportDiagnostic own))
		{
			return own;
		}

		// The line of a category leaves out the rules that their package has off.
		return rule.IsOnByDefault && _settings.TryGetValue($"dotnet_analyzer_diagnostic.category-{rule.Category}.severity", out string? level)
			? LevelNames.Parse(level)
			: rule.Level;
	}
	#endregion
}
