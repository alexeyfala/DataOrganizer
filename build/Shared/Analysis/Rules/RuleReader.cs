using Microsoft.CodeAnalysis;

namespace DataOrganizer.Build;

/// <summary>
/// Finds the rules of the analyzers and their levels in the folders of the code.
/// </summary>
internal static class RuleReader
{
	#region Methods
	/// <summary>
	/// Builds a target of each folder and reads the rules, sorted by id.
	/// </summary>
	public static IReadOnlyList<ReportedRule> Read()
	{
		IReadOnlyList<RuleSetting> settings = RuleSettings.Read();

		ReportedRule[] built =
		[
			.. RuleScope
				.All
				.SelectMany(static scope => ReadFolder(scope).Select(rule => new { scope.Folder, Rule = rule }))
				.GroupBy(static x => x.Rule.Id, StringComparer.Ordinal)
				.Select(group => new ReportedRule
				{
					HelpLink = group.First().Rule.HelpLink,
					Id = group.Key,
					IsEditorOnly = false,
					Levels = group.ToDictionary(static x => x.Folder, x => new RuleLevel(x.Rule.Level, FindReason(settings, group.Key, x.Rule.Level))),
					Title = group.First().Rule.Title
				})
		];

		HashSet<string> builtIds = [.. built.Select(static x => x.Id)];

		return
		[
			.. settings
				.Where(x => !builtIds.Contains(x.Id))
				.DistinctBy(static x => x.Id)
				.Select(ToEditorRule)
				.Concat(built)
				.OrderBy(static x => x.Id, StringComparer.OrdinalIgnoreCase)
		];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the comment of the line that gives a rule its level, empty when no line gives it.
	/// </summary>
	private static string FindReason(
		IReadOnlyList<RuleSetting> settings,
		string id,
		ReportDiagnostic level)
	{
		return settings.FirstOrDefault(x => x.Id == id && x.Level == level)?.Comment ?? string.Empty;
	}

	/// <summary>
	/// Builds the target of a folder and reads its rules, each with its level in the folder.
	/// </summary>
	private static LoggedRule[] ReadFolder(RuleScope scope)
	{
		DirectoryInfo logs = Directory.CreateTempSubdirectory();

		try
		{
			string log = Path.Combine(logs.FullName, "rules.sarif");

			RuleLog.Create(scope.Target, log);

			FolderLevels levels = new(scope.Folder);

			return
			[
				.. RuleLog.Read(log).Select(x => x with
				{
					Level = levels.Resolve(x)
				})
			];
		}
		finally
		{
			logs.Delete(recursive: true);
		}
	}

	/// <summary>
	/// Makes a rule that no build knows from its line in the settings.
	/// </summary>
	private static ReportedRule ToEditorRule(RuleSetting setting)
	{
		return new ReportedRule
		{
			HelpLink = string.Empty,
			Id = setting.Id,
			IsEditorOnly = true,
			Levels = new Dictionary<string, RuleLevel>
			{
				[RuleScope.All[0].Folder] = new(setting.Level, setting.Comment)
			},
			Title = RuleSettings.ReadTitle(setting)
		};
	}
	#endregion
}
