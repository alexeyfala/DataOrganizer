using Microsoft.CodeAnalysis;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

/// <summary>
/// The log of the compiler (SARIF), which lists every rule of the analyzers of a build.
/// </summary>
internal static partial class RuleLog
{
	#region Methods
	/// <summary>
	/// Builds a project or a program with a log.
	/// </summary>
	/// <param name="target">Path of the project or the program, relative to the root of the repository.</param>
	/// <param name="file">Full path of the log.</param>
	public static void Create(string target, string file)
	{
		// The program that runs holds its Debug build, and an incremental build may skip the compiler and its log.
		ExternalTool.Run(
			"dotnet",
			[
				"build",
				target,
				"--configuration",
				"Release",
				"--no-incremental",
				"--verbosity",
				"quiet",
				"--nologo",
				$"-p:ErrorLog={file}%2Cversion=2.1"
			]);
	}

	/// <summary>
	/// Reads the rules of a log, without the warnings of the compiler itself and without the parts of a rule that have an
	/// id of their own, as RCS1002FadeOut.
	/// </summary>
	public static IReadOnlyList<LoggedRule> Read(string file)
	{
		using FileStream stream = File.OpenRead(file);

		using JsonDocument log = JsonDocument.Parse(stream);

		JsonElement run = log.RootElement.GetProperty("runs")[0];

		// The levels of the files differ only by the lines of the settings, which go before the log: any level will do.
		Dictionary<string, JsonElement> configurations = run
			.GetProperty("invocations")[0]
			.GetProperty("ruleConfigurationOverrides")
			.EnumerateArray()
			.DistinctBy(static x => ReadId(x.GetProperty("descriptor")))
			.ToDictionary(static x => ReadId(x.GetProperty("descriptor")), static x => x.GetProperty("configuration"));

		return
		[
			.. run
				.GetProperty("tool")
				.GetProperty("driver")
				.GetProperty("rules")
				.EnumerateArray()
				.Where(static x => RuleIdRegex().IsMatch(ReadId(x)))
				.DistinctBy(ReadId)
				.Select(x => ToRule(x, configurations))
		];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the id of a rule.
	/// </summary>
	private static string ReadId(JsonElement rule) => rule.GetProperty("id").GetString()!;

	/// <summary>
	/// Reads the level of a configuration, a warning when it names none.
	/// </summary>
	private static ReportDiagnostic ReadLevel(JsonElement configuration)
	{
		if (configuration.TryGetProperty("enabled", out JsonElement enabled) && !enabled.GetBoolean())
		{
			return ReportDiagnostic.Suppress;
		}

		return configuration.TryGetProperty("level", out JsonElement level)
			? LevelNames.Parse(level.GetString()!)
			: ReportDiagnostic.Warn;
	}

	/// <summary>
	/// The id of a rule: letters other than the CS of the compiler and a number, with one more letter at most, as
	/// SX1309S.
	/// </summary>
	[GeneratedRegex(@"^(?!CS\d)[A-Za-z]+\d+[A-Z]?$")]
	private static partial Regex RuleIdRegex();

	/// <summary>
	/// Makes a rule of its description in the log.
	/// </summary>
	private static LoggedRule ToRule(JsonElement rule, Dictionary<string, JsonElement> configurations)
	{
		string id = ReadId(rule);

		JsonElement properties = rule.GetProperty("properties");

		ReportDiagnostic defaultLevel = rule.TryGetProperty("defaultConfiguration", out JsonElement configuration)
			? ReadLevel(configuration)
			: ReportDiagnostic.Warn;

		return new LoggedRule
		{
			Category = properties.TryGetProperty("category", out JsonElement category) ? category.GetString()! : string.Empty,
			HelpLink = rule.TryGetProperty("helpUri", out JsonElement link) ? link.GetString()! : string.Empty,
			Id = id,
			IsConfigurable = !properties.TryGetProperty("tags", out JsonElement tags)
				|| !tags.EnumerateArray().Any(static x => x.ValueEquals(WellKnownDiagnosticTags.NotConfigurable)),
			IsOnByDefault = defaultLevel != ReportDiagnostic.Suppress,
			Level = configurations.TryGetValue(id, out JsonElement changed) ? ReadLevel(changed) : defaultLevel,
			Title = rule.TryGetProperty("shortDescription", out JsonElement title) ? title.GetProperty("text").GetString()! : string.Empty
		};
	}
	#endregion
}
