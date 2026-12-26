// Pairs with Code_Analysis.md.

#:package System.CommandLine
#:include ../../Shared/Analysis/AnalyzerRun.cs
#:include ../../Shared/Analysis/Finding.cs
#:include ../../Shared/Analysis/FindingGrouper.cs
#:include ../../Shared/Analysis/FindingParser.cs
#:include ../../Shared/Analysis/MessageKind.cs
#:include ../../Shared/Analysis/Place.cs
#:include ../../Shared/Analysis/ReportPatterns.cs
#:include ../../Shared/Analysis/RuleGroup.cs
#:include ../../Shared/Analysis/SimilarMessages.cs
#:include ../../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;

RootCommand command =
[
	with("Lists the findings of the latest run of the analyzers, grouped by rule; a finding that two tools report appears once.")
];

command.SetAction(static _ => ListFindings());

return command.Parse(args).Invoke();

static int ListFindings()
{
	AnalyzerRun run = AnalyzerRun.FindLatest();

	Finding[] findings = [.. FindingParser.Parse(File.ReadLines(run.OutputFile))];

	foreach (string line in TextReport.Write(findings.Length, FindingGrouper.Group(findings)))
	{
		Console.WriteLine(line);
	}

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Lists the findings by rule: the level, the number and the message of each rule once, then its places.
	/// </summary>
	internal static class TextReport
	{
		#region Methods
		/// <summary>
		/// Lists the lines of the report.
		/// </summary>
		public static IEnumerable<string> Write(int count, IReadOnlyList<RuleGroup> groups)
		{
			yield return $"Findings  ({count})";

			foreach (RuleGroup rule in groups)
			{
				string? ruleLine = $"{rule.Rule}  ({rule.Count})";

				yield return string.Empty;

				foreach (MessageKind kind in rule.Kinds)
				{
					if (rule.Kinds.Count == 1)
					{
						yield return $"{ruleLine}  {kind.Message}";
					}
					else
					{
						if (ruleLine is not null)
						{
							yield return ruleLine;

							ruleLine = null;
						}

						yield return $"  {kind.Message}  ({kind.Places.Count})";
					}

					foreach (Place place in kind.Places)
					{
						string names = string.Join(", ", place.Names);

						string where = place.Line != 0 ? $"{place.File}:{place.Line}" : place.File;

						yield return names.Length > 0 ? $"    {where}  {names}" : $"    {where}";
					}
				}
			}
		}
		#endregion
	}
}
