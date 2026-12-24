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
using System.Text;
using System.Text.RegularExpressions;

RootCommand command =
[
	with(
		"Writes the findings of the latest run of the analyzers as a Markdown table into the folder of the run, grouped " +
		"by rule, with links to their places; a finding that two tools report appears once.")
];

command.SetAction(static _ => WriteReport());

return command.Parse(args).Invoke();

static int WriteReport()
{
	AnalyzerRun run = AnalyzerRun.FindLatest();

	Finding[] findings = [.. FindingParser.Parse(File.ReadLines(run.OutputFile))];

	string report = Path.Combine(run.Folder, "report.md");

	// The byte order mark tells every editor the encoding.
	File.WriteAllLines(report, MarkdownReport.Write(findings.Length, FindingGrouper.Group(findings)), Encoding.UTF8);

	Console.WriteLine($"Wrote {report}");

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Writes the report as a Markdown table whose links to the places work from the folder of a run.
	/// </summary>
	internal static partial class MarkdownReport
	{
		#region Data
		/// <summary>
		/// Path from the folder of a run to the root of the repository, where the places of the findings start.
		/// </summary>
		private const string RootLink = "../../";
		#endregion

		#region Methods
		/// <summary>
		/// Lists the lines of the report: the number of findings, then a row for each kind of message of a rule, with its
		/// places as links.
		/// </summary>
		public static IEnumerable<string> Write(int count, IReadOnlyList<RuleGroup> groups)
		{
			yield return $"# Findings ({count})";

			if (groups.Count > 0)
			{
				yield return string.Empty;

				yield return "| Rule | Level | Count | Message | Places |";

				yield return "| --- | --- | ---: | --- | --- |";
			}

			foreach (RuleGroup rule in groups)
			{
				string id = Text(rule.Id.Length > 0 ? rule.Id : rule.Level);

				foreach (MessageKind kind in rule.Kinds)
				{
					string places = string.Join("<br>", kind.Places.Select(LinkWithNames));

					yield return $"| {id} | {rule.Level} | {kind.Places.Count} | {Message(kind.Message)} | {places} |";
				}
			}
		}
		#endregion

		#region Helpers
		/// <summary>
		/// A run of backticks.
		/// </summary>
		[GeneratedRegex("`+")]
		private static partial Regex BackticksRegex();

		/// <summary>
		/// Shows a name of a message as code, without its quotes; the fence is longer than any run of backticks inside,
		/// as in the generic name List`1.
		/// </summary>
		private static string Code(string name)
		{
			string code = QuotedNameRegex().Replace(name, "$1");

			int longest = BackticksRegex().Matches(code).Select(static x => x.Length).DefaultIfEmpty(0).Max();

			string fence = new('`', longest + 1);

			if (code.StartsWith('`', StringComparison.Ordinal) || code.EndsWith('`', StringComparison.Ordinal))
			{
				code = $" {code} ";
			}

			return $"{fence}{code}{fence}";
		}

		/// <summary>
		/// Gives a place as a link to its file, with the line in its text; a place that is no file, such as a tool, or a
		/// file on another drive stays as text.
		/// </summary>
		private static string Link(string file, int line)
		{
			string path = (file.StartsWith(@".\", StringComparison.Ordinal) ? file[2..] : file).Replace('\\', '/');

			string text = Text(line != 0 ? $"{path}:{line}" : path);

			if (Path.IsPathRooted(file) || !File.Exists(Path.Combine(RepositoryPaths.Root, file)))
			{
				return text;
			}

			string target = string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

			return $"[{text}]({RootLink}{target})";
		}

		/// <summary>
		/// Gives a place as its link, with the names that differ after it.
		/// </summary>
		private static string LinkWithNames(Place place)
		{
			string link = Link(place.File, place.Line);

			return place.Names.Count > 0 ? $"{link} — {string.Join(", ", place.Names.Select(Code))}" : link;
		}

		/// <summary>
		/// Signs that Markdown escapes: those of its syntax anywhere; any sign that starts a word, and a colon or a dash
		/// right after the first letter of a word, as the preview of Visual Studio turns a word that starts as :) or ->
		/// into an emoji.
		/// </summary>
		[GeneratedRegex(@"[\\`*_\[\]<>|~&]|(?<=^|\s)[!-/:-@\[-`{-~]|(?<=(?:^|\s)[A-Za-z0-9])[:-]")]
		private static partial Regex MarkdownSignRegex();

		/// <summary>
		/// Gives a message with its names as code and the rest as escaped text.
		/// </summary>
		private static string Message(string text)
		{
			StringBuilder result = new();

			int at = 0;

			foreach (Match match in ReportPatterns.MessageName().Matches(text))
			{
				result
					.Append(Text(text[at..match.Index]))
					.Append(Code(match.Value));

				at = match.Index + match.Length;
			}

			return result
				.Append(Text(text[at..]))
				.ToString();
		}

		/// <summary>
		/// A name in quotes, with the name inside as its first group.
		/// </summary>
		[GeneratedRegex("^'(.*)'$")]
		private static partial Regex QuotedNameRegex();

		/// <summary>
		/// Gives plain text escaped for Markdown, so it shows as written.
		/// </summary>
		private static string Text(string text)
		{
			return MarkdownSignRegex().Replace(text, @"\$&");
		}
		#endregion
	}
}
