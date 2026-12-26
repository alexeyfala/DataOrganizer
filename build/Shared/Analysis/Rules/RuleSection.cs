namespace DataOrganizer.Build;

/// <summary>
/// Writes the rules of the analyzers as a section of a Markdown document.
/// </summary>
internal static class RuleSection
{
	#region Methods
	/// <summary>
	/// Lists the lines of the section: the numbers by analyzer, then the rules by what they do.
	/// </summary>
	public static IEnumerable<string> Write(IReadOnlyList<ReportedRule> rules)
	{
		return
		[
			"## Analyzer rules",
			string.Empty,
			"Not listed: the warnings of the compiler (CS) and the rules that only some projects get, from a library package or from the SDK of macOS.",
			string.Empty,
			.. WriteNumbers(rules),
			.. WriteWithReasons("Off", "Off by default in the package.", rules.Where(static x => x.MainLevel.State == RuleState.Off)),
			.. WriteDifferences(rules),
			.. WriteWithReasons("Hints", "A hint by default in the package.", rules.Where(static x => x.MainLevel.State == RuleState.Hint)),
			.. WriteOn(rules)
		];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Groups rules by their analyzer, sorted by its name.
	/// </summary>
	private static IEnumerable<IGrouping<string, ReportedRule>> GroupByAnalyzer(IEnumerable<ReportedRule> rules)
	{
		return rules
			.GroupBy(static x => AnalyzerNames.Find(x.Id), StringComparer.Ordinal)
			.OrderBy(static x => x.Key, StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Gives the id of a rule, as a link to its documentation when it has one.
	/// </summary>
	private static string Link(ReportedRule rule)
	{
		return rule.HelpLink.Length > 0 ? $"[{rule.Id}]({rule.HelpLink})" : rule.Id;
	}

	/// <summary>
	/// Gives the title of a rule, with a mark when the build never checks the rule.
	/// </summary>
	private static string Title(ReportedRule rule)
	{
		string title = MarkdownText.Escape(rule.Title);

		return rule.IsEditorOnly ? $"{title} (only Visual Studio and dotnet format)" : title;
	}

	/// <summary>
	/// Lists the rules whose level differs between the folders of the code.
	/// </summary>
	private static IEnumerable<string> WriteDifferences(IReadOnlyList<ReportedRule> rules)
	{
		string[] folders = [.. RuleScope.All.Select(static x => x.Folder)];

		yield return "### Other levels in a folder";

		yield return string.Empty;

		yield return $"| Rule | {string.Join(" | ", folders)} | Reason |";

		yield return $"| --- | {string.Join(" | ", folders.Select(static _ => "---"))} | --- |";

		foreach (ReportedRule rule in rules.Where(static x => x.Levels.Values.DistinctBy(static y => y.Value).Skip(1).Any()))
		{
			string levels = string.Join(" | ", folders.Select(x => rule.Levels.TryGetValue(x, out RuleLevel? level) ? LevelNames.Write(level.Value) : string.Empty));

			string reasons = string.Join("<br>", rule.Levels.Values.Select(static x => x.Reason).Where(static x => x.Length > 0).Distinct().Select(MarkdownText.Escape));

			yield return $"| {Link(rule)} {Title(rule)} | {levels} | {reasons} |";
		}

		yield return string.Empty;
	}

	/// <summary>
	/// Lists the number of the rules of each analyzer by what they do, and the folders whose builds run it.
	/// </summary>
	private static IEnumerable<string> WriteNumbers(IReadOnlyList<ReportedRule> rules)
	{
		yield return "| Analyzer | Folders | On | Hints | Off |";

		yield return "| --- | --- | ---: | ---: | ---: |";

		foreach (IGrouping<string, ReportedRule> analyzer in GroupByAnalyzer(rules))
		{
			IEnumerable<string> folders = RuleScope.All.Select(static x => x.Folder).Where(x => analyzer.Any(y => y.Levels.ContainsKey(x)));

			yield return WriteNumbers(analyzer.Key, string.Join(", ", folders), [.. analyzer]);
		}

		yield return WriteNumbers("**All**", string.Empty, rules);

		yield return string.Empty;
	}

	/// <summary>
	/// Gives a row of the numbers of rules by what they do.
	/// </summary>
	private static string WriteNumbers(
		string name,
		string folders,
		IReadOnlyList<ReportedRule> rules)
	{
		ILookup<RuleState, ReportedRule> states = rules.ToLookup(static x => x.MainLevel.State);

		return $"| {name} | {folders} | {states[RuleState.On].Count()} | {states[RuleState.Hint].Count()} | {states[RuleState.Off].Count()} |";
	}

	/// <summary>
	/// Lists the rules that report a warning or an error.
	/// </summary>
	private static IEnumerable<string> WriteOn(IReadOnlyList<ReportedRule> rules)
	{
		yield return "### On";

		yield return string.Empty;

		foreach (IGrouping<string, ReportedRule> analyzer in GroupByAnalyzer(rules.Where(static x => x.MainLevel.State == RuleState.On)))
		{
			yield return $"#### {analyzer.Key}";

			yield return string.Empty;

			yield return "| Rule | Level | Title |";

			yield return "| --- | --- | --- |";

			foreach (ReportedRule rule in analyzer)
			{
				yield return $"| {Link(rule)} | {LevelNames.Write(rule.MainLevel.Value)} | {Title(rule)} |";
			}

			yield return string.Empty;
		}
	}

	/// <summary>
	/// Lists rules by the reason of their level, the rules without one last.
	/// </summary>
	/// <param name="heading">Heading of the list.</param>
	/// <param name="packageReason">Reason of the rules whose level comes from their package.</param>
	/// <param name="rules">Rules to list.</param>
	private static IEnumerable<string> WriteWithReasons(
		string heading,
		string packageReason,
		IEnumerable<ReportedRule> rules)
	{
		yield return $"### {heading}";

		yield return string.Empty;

		foreach (IGrouping<string, ReportedRule> analyzer in GroupByAnalyzer(rules))
		{
			yield return $"#### {analyzer.Key}";

			yield return string.Empty;

			yield return "| Rules | Reason |";

			yield return "| --- | --- |";

			foreach (IGrouping<string, ReportedRule> group in analyzer.GroupBy(static x => x.MainLevel.Reason, StringComparer.Ordinal).OrderBy(static x => x.Key.Length == 0))
			{
				string names = string.Join("<br>", group.Select(static x => $"{Link(x)} {Title(x)}"));

				yield return $"| {names} | {(group.Key.Length > 0 ? MarkdownText.Escape(group.Key) : packageReason)} |";
			}

			yield return string.Empty;
		}
	}
	#endregion
}
