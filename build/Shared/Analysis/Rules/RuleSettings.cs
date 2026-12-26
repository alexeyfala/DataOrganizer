using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

/// <summary>
/// The settings of the repository that give the rules their levels.
/// </summary>
internal static partial class RuleSettings
{
	#region Properties
	/// <summary>
	/// Gets the full paths of the files with the settings.
	/// </summary>
	public static IReadOnlyList<string> Files { get; } =
	[
		Path.Combine(RepositoryPaths.Root, ".editorconfig"),
		Path.Combine(RepositoryPaths.Root, ".globalconfig")
	];
	#endregion

	#region Methods
	/// <summary>
	/// Reads the lines that give a rule its level, each with the comment of its group: the lines up to the next empty one.
	/// </summary>
	public static IReadOnlyList<RuleSetting> Read()
	{
		return
		[
			.. Files
				.SelectMany(static x => File.ReadAllText(x).ReplaceLineEndings("\n").Split("\n\n"))
				.SelectMany(ReadGroup)
		];
	}

	/// <summary>
	/// Reads the title of a rule from the comment of its line, which gives it in parentheses after the ids; the whole
	/// comment when it gives none.
	/// </summary>
	public static string ReadTitle(RuleSetting setting)
	{
		Match match = TitleRegex().Match(setting.Comment);

		return match.Success ? match.Groups["title"].Value : setting.Comment;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// A line that gives a rule its level.
	/// </summary>
	[GeneratedRegex(@"^dotnet_diagnostic\.(?<id>\w+)\.severity\s*=\s*(?<level>\w+)")]
	private static partial Regex LevelLineRegex();

	/// <summary>
	/// Reads the lines of a group.
	/// </summary>
	private static IEnumerable<RuleSetting> ReadGroup(string group)
	{
		string[] lines = group.Split('\n');

		string comment = string.Join(' ', lines.Where(static x => x.StartsWith('#', StringComparison.Ordinal)).Select(static x => x.TrimStart('#', ' ')));

		return lines
			.Select(static x => LevelLineRegex().Match(x))
			.Where(static x => x.Success)
			.Select(x => new RuleSetting
			{
				Comment = comment,
				Id = x.Groups["id"].Value,
				Level = LevelNames.Parse(x.Groups["level"].Value)
			});
	}

	/// <summary>
	/// The ids at the start of a comment and the title in parentheses after them.
	/// </summary>
	[GeneratedRegex(@"^[\w, ]+ \((?<title>[^)]+)\)")]
	private static partial Regex TitleRegex();
	#endregion
}
