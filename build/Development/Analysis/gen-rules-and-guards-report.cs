// Pairs with Code_Analysis.md.

#:package Microsoft.CodeAnalysis.CSharp
#:package System.CommandLine
#:include ../../Shared/Analysis/CompilerLog.cs
#:include ../../Shared/Analysis/Guards/GuardClass.cs
#:include ../../Shared/Analysis/Guards/GuardReader.cs
#:include ../../Shared/Analysis/Guards/GuardSection.cs
#:include ../../Shared/Analysis/Guards/SummaryText.cs
#:include ../../Shared/Analysis/MarkdownText.cs
#:include ../../Shared/Analysis/Rules/AnalyzerNames.cs
#:include ../../Shared/Analysis/Rules/FolderLevels.cs
#:include ../../Shared/Analysis/Rules/LevelNames.cs
#:include ../../Shared/Analysis/Rules/LoggedRule.cs
#:include ../../Shared/Analysis/Rules/ReportedRule.cs
#:include ../../Shared/Analysis/Rules/RuleLevel.cs
#:include ../../Shared/Analysis/Rules/RuleLog.cs
#:include ../../Shared/Analysis/Rules/RuleReader.cs
#:include ../../Shared/Analysis/Rules/RuleScope.cs
#:include ../../Shared/Analysis/Rules/RuleSection.cs
#:include ../../Shared/Analysis/Rules/RuleSetting.cs
#:include ../../Shared/Analysis/Rules/RuleSettings.cs
#:include ../../Shared/Analysis/Rules/RuleState.cs
#:include ../../Shared/ExternalTool.cs
#:include ../../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Text;

RootCommand command =
[
	with(
		"Writes a Markdown document about the checks of the code: the rules of the analyzers, on and off, with the " +
		"reasons, and the guard tests with their descriptions.")
];

command.SetAction(static _ => WriteReport());

return command.Parse(args).Invoke();

static int WriteReport()
{
	string report = Path.Combine(RepositoryPaths.AnalyzersFolder, "rules-and-guards.md");

	string[] lines =
	[
		"# Rules and guards",
		string.Empty,
		"- [Analyzer rules](#analyzer-rules): [off](#off), [other levels in a folder](#other-levels-in-a-folder), [hints](#hints), [on](#on)",
		"- [Guards](#guards)",
		string.Empty,
		.. RuleSection.Write(RuleReader.Read()),
		.. GuardSection.Write(GuardReader.Read(), rootLink: "../")
	];

	Directory.CreateDirectory(RepositoryPaths.AnalyzersFolder);

	// The byte order mark tells every editor the encoding.
	File.WriteAllLines(report, lines, Encoding.UTF8);

	Console.WriteLine($"Wrote {report}");

	return 0;
}
