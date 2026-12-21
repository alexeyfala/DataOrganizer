// Pairs with Code_Analysis.md.

#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

Option<bool> markdownOption = new("--markdown")
{
	Description = "Writes the report as a Markdown table whose links to the places work from a folder right below the root of the repository."
};

RootCommand command =
[
	with(
		"Lists the findings of every analyzer of the solution and of the programs of build, grouped by rule: rebuilds " +
		"them and runs dotnet format without changing the code; a finding that two tools report appears once. A failed " +
		"build ends the program with exit code 1."),
	markdownOption
];

command.SetAction((parseResult, cancellationToken) => ReportAsync(parseResult.GetValue(markdownOption), cancellationToken));

return await command
	.Parse(args)
	.InvokeAsync()
	.ConfigureAwait(false);

static async Task<int> ReportAsync(bool markdown, CancellationToken cancellationToken)
{
	string solution = Path.Combine(RepositoryPaths.Root, "DataOrganizerApp.slnx");

	string programFolder = Path.Combine(RepositoryPaths.Root, "build");

	// The shared files of the programs are checked as parts of the programs that include them.
	string[] programs =
	[
		.. Directory
			.EnumerateFiles(programFolder, "*.cs", SearchOption.AllDirectories)
			.Where(x => !Path.GetRelativePath(programFolder, x).StartsWith($"Shared{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
			.Order(StringComparer.OrdinalIgnoreCase)
	];

	string[] targets = [solution, .. programs];

	// The report runs from its own build in Debug, which it holds, so the programs build in Release.
	string[][] builds =
	[
		["build", solution, "--no-incremental", "-v", "q", "--nologo"],
		.. programs.Select(static x => (string[])["build", x, "--no-incremental", "-c", "Release", "-v", "q", "--nologo"])
	];

	List<string> buildLines = [];

	bool buildFailed = false;

	foreach (string[] arguments in builds)
	{
		CommandResult build = await DotnetCommand
			.RunAsync(arguments, invariantCulture: false, cancellationToken)
			.ConfigureAwait(false);

		buildLines.AddRange(build.Lines);

		buildFailed |= build.ExitCode != 0;
	}

	// Without the build, dotnet format reports the code as if no reference loaded, so its findings say nothing.
	if (buildFailed)
	{
		foreach (string line in BuildFailure.Write(buildLines, markdown))
		{
			Console.WriteLine(line);
		}

		return 1;
	}

	List<string> formatLines = [];

	string[] checks = ["analyzers", "style"];

	foreach (string target in targets)
	{
		foreach (string check in checks)
		{
			// Without --verify-no-changes, dotnet format would apply the fixes of the rules.
			CommandResult format = await DotnetCommand
				.RunAsync(["format", check, target, "--verify-no-changes", "--severity", "info", "--no-restore"], invariantCulture: true, cancellationToken)
				.ConfigureAwait(false);

			formatLines.AddRange(format.Lines);
		}
	}

	Finding[] findings = [.. FindingParser.Parse([.. buildLines, .. formatLines])];

	IReadOnlyList<RuleGroup> groups = FindingGrouper.Group(SimilarMessages.Merge(findings));

	IEnumerable<string> report = markdown ? MarkdownReport.Write(findings.Length, groups) : TextReport.Write(findings.Length, groups);

	foreach (string line in report)
	{
		Console.WriteLine(line);
	}

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Lines of the report when a build fails.
	/// </summary>
	internal static class BuildFailure
	{
		#region Methods
		/// <summary>
		/// Lists the errors of the builds: as printed in the text report, as findings in the Markdown one.
		/// </summary>
		public static IEnumerable<string> Write(IReadOnlyList<string> buildLines, bool markdown)
		{
			string[] errors = [.. buildLines.Where(FindingParser.IsError)];

			return markdown
				?
				[
					"# Build failed",
					string.Empty,
					.. FindingParser
						.Parse(errors)
						.Select(static x => $"- {MarkdownReport.Link(x.File, x.Line)} {MarkdownReport.Text(x.Id)}: {MarkdownReport.Message(x.Text)}")
				]
				: ["Build failed", .. errors.Select(static x => x.Trim()).Distinct(StringComparer.Ordinal)];
		}
		#endregion
	}

	/// <summary>
	/// Exit code and output lines of a finished command.
	/// </summary>
	/// <param name="ExitCode">Exit code of the command.</param>
	/// <param name="Lines">Lines of its output, then of its error stream, where dotnet format writes its findings.</param>
	internal sealed record CommandResult(int ExitCode, IReadOnlyList<string> Lines);

	/// <summary>
	/// Runs dotnet commands from the root of the repository.
	/// </summary>
	internal static class DotnetCommand
	{
		#region Methods
		/// <summary>
		/// Runs a dotnet command to its end and collects its output.
		/// </summary>
		/// <param name="arguments">Arguments of the command.</param>
		/// <param name="invariantCulture">Whether the command runs in the invariant culture, the only way to make dotnet
		/// format write English; the build stays out of it, as it creates the cultures of the satellite resources.</param>
		/// <param name="cancellationToken">Cancels the wait for the command.</param>
		public static async Task<CommandResult> RunAsync(
			IEnumerable<string> arguments,
			bool invariantCulture,
			CancellationToken cancellationToken)
		{
			ProcessStartInfo start = new("dotnet", arguments)
			{
				RedirectStandardError = true,
				RedirectStandardOutput = true,
				StandardErrorEncoding = Encoding.UTF8,
				StandardOutputEncoding = Encoding.UTF8,
				WorkingDirectory = RepositoryPaths.Root
			};

			// The commands write UTF-8 in English, with a console or without one.
			start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";

			start.Environment["DOTNET_CLI_FORCE_UTF8_ENCODING"] = "true";

			if (invariantCulture)
			{
				start.Environment["DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"] = "true";
			}

			using Process process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start.");

			// Both streams are read at once: a full buffer of one would stall the process.
			Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);

			Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);

			await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

			string[] lines = [.. SplitLines(await output.ConfigureAwait(false)), .. SplitLines(await error.ConfigureAwait(false))];

			return new CommandResult(process.ExitCode, lines);
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Splits a text into its lines, none for an empty text.
		/// </summary>
		private static string[] SplitLines(string text)
		{
			return text.Length == 0 ? [] : text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
		}
		#endregion
	}

	/// <summary>
	/// A finding at its place, with its rule and message.
	/// </summary>
	internal sealed record Finding
	{
		#region Properties
		/// <summary>
		/// Place of the finding: a path relative to the root of the repository, or as printed when it is no path on the
		/// disk.
		/// </summary>
		public required string File { get; init; }

		/// <summary>
		/// Id of the rule, empty when the tool gives none.
		/// </summary>
		public required string Id { get; init; }

		/// <summary>
		/// What tells the finding apart from another: its place, rule and message as printed.
		/// </summary>
		public required string Key { get; init; }

		/// <summary>
		/// Level of the finding: info, warning or error.
		/// </summary>
		public required string Level { get; init; }

		/// <summary>
		/// Line of the place, 0 when there is none.
		/// </summary>
		public required int Line { get; init; }

		/// <summary>
		/// Gets the names in the message, in their order.
		/// </summary>
		public IReadOnlyList<string> Names => [.. ReportPatterns.MessageName().Matches(Text).Select(static x => x.Value)];

		/// <summary>
		/// Gets the rule with its level, as the report shows it.
		/// </summary>
		public string Rule => $"{Id}  {Level}".Trim();

		/// <summary>
		/// Gets the message with every name hidden, which tells its kind.
		/// </summary>
		public string Template => ReportPatterns.MessageName().Replace(Text, ReportPatterns.HiddenName);

		/// <summary>
		/// Message of the finding.
		/// </summary>
		public required string Text { get; init; }
		#endregion
	}

	/// <summary>
	/// Groups the findings by rule, then by kind of message; the names that differ within a kind go to its places.
	/// </summary>
	internal static class FindingGrouper
	{
		#region Methods
		/// <summary>
		/// Groups the findings, the rules sorted by name and the kinds of a rule from the most frequent.
		/// </summary>
		public static IReadOnlyList<RuleGroup> Group(IReadOnlyList<Finding> findings)
		{
			return
			[
				.. findings
					.GroupBy(static x => x.Rule, StringComparer.OrdinalIgnoreCase)
					.OrderBy(static x => x.Key, StringComparer.OrdinalIgnoreCase)
					.Select(ToRuleGroup)
			];
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Makes one kind of message: the message of its first place, with the names that differ between the places
		/// hidden, and the places with those names.
		/// </summary>
		private static MessageKind ToKind(IEnumerable<Finding> kind)
		{
			Finding[] places =
			[
				.. kind
					.OrderBy(static x => x.File, StringComparer.OrdinalIgnoreCase)
					.ThenBy(static x => x.Line)
			];

			Finding first = places[0];

			// Positions of the names that differ between the findings of this kind of message.
			int[] varying =
			[
				.. Enumerable
					.Range(0, first.Names.Count)
					.Where(i => places.Select(x => x.Names.ElementAtOrDefault(i)).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
			];

			int index = -1;

			string message = ReportPatterns.MessageName().Replace(first.Text, x => varying.Contains(++index) ? ReportPatterns.HiddenName : x.Value);

			Place[] placesOfKind =
			[
				.. places.Select(x => new Place
				{
					File = x.File,
					Line = x.Line,
					Names = [.. varying.Select(i => x.Names.ElementAtOrDefault(i) ?? string.Empty)]
				})
			];

			return new MessageKind(message, placesOfKind);
		}

		/// <summary>
		/// Makes the group of one rule.
		/// </summary>
		private static RuleGroup ToRuleGroup(IGrouping<string, Finding> rule)
		{
			MessageKind[] kinds =
			[
				.. rule
					.GroupBy(static x => x.Template, StringComparer.OrdinalIgnoreCase)
					.OrderByDescending(static x => x.Count())
					.Select(ToKind)
			];

			Finding first = rule.First();

			return new RuleGroup
			{
				Count = rule.Count(),
				Id = first.Id,
				Kinds = kinds,
				Level = first.Level,
				Rule = rule.Key
			};
		}
		#endregion
	}

	/// <summary>
	/// Reads findings from the output of the builds and of dotnet format.
	/// </summary>
	internal static class FindingParser
	{
		#region Methods
		/// <summary>
		/// Tells whether a line of output is an error as MSBuild prints it.
		/// </summary>
		public static bool IsError(string line)
		{
			Match match = ReportPatterns.FindingLine().Match(line);

			return match.Success && match.Groups["level"].Value.Equals("error", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Turns the lines that hold findings into findings, sorted by their key; a finding that two tools report comes
		/// once.
		/// </summary>
		public static IEnumerable<Finding> Parse(IEnumerable<string> lines)
		{
			return lines
				.Select(static x => ReportPatterns.FindingLine().Match(x))
				.Where(static x => x.Success)
				.Select(ToFinding)
				.DistinctBy(static x => x.Key, StringComparer.OrdinalIgnoreCase)
				.OrderBy(static x => x.Key, StringComparer.OrdinalIgnoreCase);
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Makes a finding of a line of output.
		/// </summary>
		private static Finding ToFinding(Match match)
		{
			string where = match.Groups["origin"].Value;

			string line = match.Groups["line"].Value;

			string project = match.Groups["project"].Value;

			// A finding with no line and no file stands at its project, when the line names one.
			if (line.Length == 0 && project.Length > 0 && !File.Exists(Path.Combine(RepositoryPaths.Root, where)))
			{
				where = project;
			}

			string id = match.Groups["id"].Value;

			string text = match.Groups["text"].Value;

			return new Finding
			{
				File = ToRelativePlace(where),
				Id = id,
				Key = $"{where}|{line}|{match.Groups["column"].Value}|{id}|{text}",
				Level = match.Groups["level"].Value,
				Line = line.Length > 0 ? int.Parse(line, CultureInfo.InvariantCulture) : 0,
				Text = text
			};
		}

		/// <summary>
		/// Gives a place relative to the root of the repository; a place that is no path on the disk, as a tool or a file
		/// of a source generator, or one on another drive stays as printed.
		/// </summary>
		private static string ToRelativePlace(string place)
		{
			string path = Path.Combine(RepositoryPaths.Root, place);

			if (!File.Exists(path) && !Directory.Exists(path))
			{
				return place;
			}

			string relative = Path.GetRelativePath(RepositoryPaths.Root, path);

			return Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal)
				? relative
				: $".{Path.DirectorySeparatorChar}{relative}";
		}
		#endregion
	}

	/// <summary>
	/// Writes the report as a Markdown table whose links to the places work from a folder right below the root of the
	/// repository.
	/// </summary>
	internal static partial class MarkdownReport
	{
		#region Data
		/// <summary>
		/// Path from the folder of the report to the root of the repository, where the places of the findings start.
		/// </summary>
		private const string RootLink = "../";
		#endregion

		#region Methods
		/// <summary>
		/// Gives a place as a link to its file, with the line in its text; a place that is no file, such as a tool, or a
		/// file on another drive stays as text.
		/// </summary>
		public static string Link(string file, int line)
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
		/// Gives a message with its names as code and the rest as escaped text.
		/// </summary>
		public static string Message(string text)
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
		/// Gives plain text escaped for Markdown, so it shows as written.
		/// </summary>
		public static string Text(string text)
		{
			return MarkdownSignRegex().Replace(text, @"\$&");
		}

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
		/// Gives a place as its link, with the names that differ after it. The dash is an entity, as the report goes out
		/// in the encoding of the console, which may have no such sign.
		/// </summary>
		private static string LinkWithNames(Place place)
		{
			string link = Link(place.File, place.Line);

			return place.Names.Count > 0 ? $"{link} &mdash; {string.Join(", ", place.Names.Select(Code))}" : link;
		}

		/// <summary>
		/// Signs that Markdown escapes: those of its syntax anywhere; any sign that starts a word, and a colon or a dash
		/// right after the first letter of a word, as the preview of Visual Studio turns a word that starts as :) or ->
		/// into an emoji.
		/// </summary>
		[GeneratedRegex(@"[\\`*_\[\]<>|~&]|(?<=^|\s)[!-/:-@\[-`{-~]|(?<=(?:^|\s)[A-Za-z0-9])[:-]")]
		private static partial Regex MarkdownSignRegex();

		/// <summary>
		/// A name in quotes, with the name inside as its first group.
		/// </summary>
		[GeneratedRegex("^'(.*)'$")]
		private static partial Regex QuotedNameRegex();
		#endregion
	}

	/// <summary>
	/// One kind of message of a rule, with the places that report it.
	/// </summary>
	/// <param name="Message">The message, with the names that differ between the places hidden.</param>
	/// <param name="Places">Places of the findings, sorted by file and line.</param>
	internal sealed record MessageKind(string Message, IReadOnlyList<Place> Places);

	/// <summary>
	/// A place of a finding, with the names its message differs in from the others of its kind.
	/// </summary>
	internal sealed record Place
	{
		#region Properties
		/// <summary>
		/// Place of the finding, as <see cref="Finding.File" /> gives it.
		/// </summary>
		public required string File { get; init; }

		/// <summary>
		/// Line of the place, 0 when there is none.
		/// </summary>
		public required int Line { get; init; }

		/// <summary>
		/// Names of the message that the message of the kind hides, in their order.
		/// </summary>
		public required IReadOnlyList<string> Names { get; init; }
		#endregion
	}

	/// <summary>
	/// Patterns of the findings and of their messages.
	/// </summary>
	internal static partial class ReportPatterns
	{
		#region Data
		/// <summary>
		/// Stand-in for a name in the template of a message.
		/// </summary>
		public const string HiddenName = "'...'";
		#endregion

		#region Methods
		/// <summary>
		/// A finding as MSBuild prints it: origin(place): subcategory level id: text (help link) [project::target
		/// framework]. The origin is a file or a tool, as CSC; the place, the subcategory, the id and the project may be
		/// missing.
		/// </summary>
		[GeneratedRegex(@"^\s*(?<origin>.+?)(?:\((?<line>\d+)(?:,(?<column>\d+))?(?:[-,]\d+)*\))? ?: (?:\S+ )?(?<level>info|warning|error) (?<id>\w*): (?<text>.+?)(?: \(https?://\S+\))?(?: \[(?<project>[^\[\]]+?)(?:::[^\]]*)?\])?$", RegexOptions.IgnoreCase)]
		public static partial Regex FindingLine();

		/// <summary>
		/// A name in a message: one in quotes, where the apostrophe inside a word, as in "user's", opens none; or a full
		/// name with dots that ends the message, as CA1707 writes a type name.
		/// </summary>
		[GeneratedRegex(@"(?<=^|[\s(])'[^']+'(?=[\s.,;:)]|$)|(?<=\s)(?:\w+\.)+\w+(?=\.?$)")]
		public static partial Regex MessageName();
		#endregion
	}

	/// <summary>
	/// The findings of one rule, by kind of message.
	/// </summary>
	internal sealed record RuleGroup
	{
		#region Properties
		/// <summary>
		/// Number of the findings.
		/// </summary>
		public required int Count { get; init; }

		/// <summary>
		/// Id of the rule, empty when the tool gives none.
		/// </summary>
		public required string Id { get; init; }

		/// <summary>
		/// Kinds of message, from the most frequent.
		/// </summary>
		public required IReadOnlyList<MessageKind> Kinds { get; init; }

		/// <summary>
		/// Level of the findings.
		/// </summary>
		public required string Level { get; init; }

		/// <summary>
		/// The rule with its level, as the report shows it.
		/// </summary>
		public required string Rule { get; init; }
		#endregion
	}

	/// <summary>
	/// Makes the messages of one rule that differ in a few words one kind: each such word becomes a name in quotes.
	/// </summary>
	internal static partial class SimilarMessages
	{
		#region Methods
		/// <summary>
		/// Gives the findings in their order, the messages of each such group rewritten.
		/// </summary>
		public static IReadOnlyList<Finding> Merge(IReadOnlyList<Finding> findings)
		{
			// Messages of one rule with as many words form a group.
			Dictionary<string, int[]?> varyingByGroup = findings
				.GroupBy(GroupKey, StringComparer.OrdinalIgnoreCase)
				.ToDictionary(static x => x.Key, FindVaryingWords, StringComparer.OrdinalIgnoreCase);

			return [.. findings.Select(x => varyingByGroup[GroupKey(x)] is { } varying ? x with { Text = Rewrite(x, varying) } : x)];
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Gives the positions of the words in which the messages of a group differ, or null when the group has one kind
		/// of message or its messages differ in more than a third of their words, which keeps them apart.
		/// </summary>
		private static int[]? FindVaryingWords(IEnumerable<Finding> group)
		{
			string[][] words =
			[
				.. group
					.Select(static x => x.Template)
					.Distinct(StringComparer.OrdinalIgnoreCase)
					.Select(static x => x.Split(' '))
			];

			if (words.Length < 2)
			{
				return null;
			}

			int count = words[0].Length;

			int[] varying = [.. Enumerable.Range(0, count).Where(i => words.Select(x => x[i]).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)];

			return varying.Length * 3 > count ? null : varying;
		}

		/// <summary>
		/// Gives the key of the group of a finding: its rule and the number of words of its message.
		/// </summary>
		private static string GroupKey(Finding finding)
		{
			return $"{finding.Rule}|{finding.Template.Split(' ').Length}";
		}

		/// <summary>
		/// Rewrites a message with each varying word as a name in quotes.
		/// </summary>
		private static string Rewrite(Finding finding, int[] varying)
		{
			Queue<string> names = new(finding.Names);

			string[] words = finding.Template.Split(' ');

			for (int i = 0; i < words.Length; i++)
			{
				string word = words[i];

				bool isName = word.Contains(ReportPatterns.HiddenName, StringComparison.Ordinal);

				// The names the template hides come back in their order.
				for (int at = word.IndexOf(ReportPatterns.HiddenName, StringComparison.Ordinal); at >= 0; at = word.IndexOf(ReportPatterns.HiddenName, StringComparison.Ordinal))
				{
					word = $"{word[..at]}{names.Dequeue()}{word[(at + ReportPatterns.HiddenName.Length)..]}";
				}

				// A varying word becomes a name; one that is a name already stays as it is.
				Match parts = WordTailRegex().Match(word);

				words[i] = varying.Contains(i) && !isName ? $"'{parts.Groups["core"].Value}'{parts.Groups["tail"].Value}" : word;
			}

			return string.Join(' ', words);
		}

		/// <summary>
		/// A word and the punctuation at its end; a closing parenthesis is punctuation only in a word without an opening
		/// one, so Method() keeps both.
		/// </summary>
		[GeneratedRegex(@"^(?<core>[^(]*?)(?<tail>[.,;:)]*)$|^(?<core>.*?)(?<tail>[.,;:]*)$")]
		private static partial Regex WordTailRegex();
		#endregion
	}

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
