// Pairs with Stryker_Mutation_Testing.md.

#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs
#:include ../Shared/Testing/MutationReports.cs
#:include ../Shared/Testing/ReportedMutant.cs
#:include ../Shared/Testing/StrykerPaths.cs
#:include ../Shared/Testing/StrykerRun.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

RootCommand command =
[
	with("Prints the scores of the latest mutation run, one line per project, and the methods that Stryker dropped in safe mode.")
];

command.SetAction(static _ => ReportScores());

return command.Parse(args).Invoke();

static int ReportScores()
{
	StrykerRun run = StrykerRun.FindLatest();

	ScoreTable.Write([.. run.ReportedProjects.Select(static x => ProjectScore.Measure(Path.GetFileName(x), MutationReports.Read(x)))]);

	string[] dropped = [.. run.ReportedProjects.SelectMany(static project => SafeModeLog
		.FindDroppedMethods(File.ReadLines(StrykerPaths.GetOutputFile(project)))
		.Distinct()
		.Select(x => $"{Path.GetFileName(project)} - {x}"))];

	if (dropped.Length > 0)
	{
		Console.WriteLine("Methods dropped in safe mode, to be checked by hand:");

		foreach (string method in dropped)
		{
			Console.WriteLine($"  {method}");
		}
	}

	if (run.UnreportedProjects.Count > 0)
	{
		Console.WriteLine("Projects without a report, see what Stryker printed:");

		foreach (string project in run.UnreportedProjects)
		{
			Console.WriteLine($"  {StrykerPaths.GetOutputFile(project)}");
		}
	}

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// The line of a project in the table of scores.
	/// </summary>
	internal sealed record ProjectScore
	{
		#region Properties
		/// <summary>
		/// Mutants that did not build, or whose method was dropped.
		/// </summary>
		public required int CompileError { get; init; }

		/// <summary>
		/// Mutants that the tests noticed.
		/// </summary>
		public required int Killed { get; init; }

		/// <summary>
		/// Every mutant planted, the ignored ones included.
		/// </summary>
		public required int Mutants { get; init; }

		/// <summary>
		/// Mutants on lines that no test runs.
		/// </summary>
		public required int NoCoverage { get; init; }

		/// <summary>
		/// Name of the project.
		/// </summary>
		public required string Project { get; init; }

		/// <summary>
		/// Score of Stryker, or a dash when no mutant was tested.
		/// </summary>
		public required string Score { get; init; }

		/// <summary>
		/// Mutants that the tests did not notice.
		/// </summary>
		public required int Survived { get; init; }

		/// <summary>
		/// Mutants whose tests ran out of time.
		/// </summary>
		public required int Timeout { get; init; }

		/// <summary>
		/// The same score without the flips of ConfigureAwait.
		/// </summary>
		public required string WithoutFlips { get; init; }
		#endregion

		#region Methods
		/// <summary>
		/// Counts the mutants of a report by status and gives the scores with and without the flips.
		/// </summary>
		public static ProjectScore Measure(string project, JsonObject report)
		{
			Dictionary<string, int> counts = [];

			Dictionary<string, int> withoutFlips = [];

			foreach (ReportedMutant mutant in MutationReports.EnumerateMutants(report))
			{
				counts[mutant.Status] = counts.GetValueOrDefault(mutant.Status) + 1;

				withoutFlips[mutant.Status] = withoutFlips.GetValueOrDefault(mutant.Status) + (mutant.IsFlip ? 0 : 1);
			}

			return new ProjectScore
			{
				CompileError = counts.GetValueOrDefault("CompileError"),
				Killed = counts.GetValueOrDefault("Killed"),
				Mutants = counts.Values.Sum(),
				NoCoverage = counts.GetValueOrDefault("NoCoverage"),
				Project = project,
				Score = FormatScore(counts),
				Survived = counts.GetValueOrDefault("Survived"),
				Timeout = counts.GetValueOrDefault("Timeout"),
				WithoutFlips = FormatScore(withoutFlips)
			};
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Gives the share of the detected mutants among the valid ones, or a dash when there are none.
		/// </summary>
		private static string FormatScore(Dictionary<string, int> counts)
		{
			int detected = counts.GetValueOrDefault("Killed") + counts.GetValueOrDefault("Timeout");

			int valid = detected + counts.GetValueOrDefault("Survived") + counts.GetValueOrDefault("NoCoverage");

			return valid == 0 ? "-" : string.Create(CultureInfo.InvariantCulture, $"{100.0 * detected / valid:N1} %");
		}
		#endregion
	}

	/// <summary>
	/// Reads the console output of Stryker.
	/// </summary>
	internal static partial class SafeModeLog
	{
		#region Methods
		/// <summary>
		/// Lists the methods that a run dropped in safe mode, as file: method.
		/// </summary>
		/// <remarks>
		/// A compile error that Stryker cannot pin on one mutant drops every mutant of its method.
		/// </remarks>
		/// <param name="output">Lines of the console output of the run.</param>
		public static IEnumerable<string> FindDroppedMethods(IEnumerable<string> output)
		{
			string file = string.Empty;

			foreach (string line in output)
			{
				Match error = UnidentifiedMutationRegex().Match(line);

				Match dropped = SafeModeRegex().Match(line);

				if (error.Success)
				{
					file = Path.GetFileName(error.Groups["file"].Value);
				}
				else if (dropped.Success)
				{
					yield return $"{file}: {dropped.Groups["method"].Value}";
				}
			}
		}
		#endregion

		#region Helpers
		/// <summary>
		/// The line that drops the mutants of a method.
		/// </summary>
		[GeneratedRegex(@"Safe Mode! Stryker will remove all mutations in (?<method>\S+)")]
		private static partial Regex SafeModeRegex();

		/// <summary>
		/// The line that names the file of a compile error that no mutant explains.
		/// </summary>
		[GeneratedRegex("An unidentified mutation in (?<file>.+?) resulted in a compile error")]
		private static partial Regex UnidentifiedMutationRegex();
		#endregion
	}

	/// <summary>
	/// A column of the table of scores.
	/// </summary>
	internal sealed record ScoreColumn
	{
		#region Properties
		/// <summary>
		/// Title of the column.
		/// </summary>
		public required string Header { get; init; }

		/// <summary>
		/// Whether the column holds numbers, which stand to the right.
		/// </summary>
		public required bool IsNumber { get; init; }

		/// <summary>
		/// Gives the value of a line in the column.
		/// </summary>
		public required Func<ProjectScore, string> Read { get; init; }
		#endregion
	}

	/// <summary>
	/// Prints the table of scores, one line per project.
	/// </summary>
	internal static class ScoreTable
	{
		#region Data
		/// <summary>
		/// Columns of the table, in their order.
		/// </summary>
		private static readonly ScoreColumn[] Columns =
		[
			new()
			{
				Header = "Project",
				IsNumber = false,
				Read = static x => x.Project
			},
			new()
			{
				Header = "Mutants",
				IsNumber = true,
				Read = static x => x.Mutants.ToString(CultureInfo.InvariantCulture)
			},
			new()
			{
				Header = "Killed",
				IsNumber = true,
				Read = static x => x.Killed.ToString(CultureInfo.InvariantCulture)
			},
			new()
			{
				Header = "Survived",
				IsNumber = true,
				Read = static x => x.Survived.ToString(CultureInfo.InvariantCulture)
			},
			new()
			{
				Header = "NoCoverage",
				IsNumber = true,
				Read = static x => x.NoCoverage.ToString(CultureInfo.InvariantCulture)
			},
			new()
			{
				Header = "Timeout",
				IsNumber = true,
				Read = static x => x.Timeout.ToString(CultureInfo.InvariantCulture)
			},
			new()
			{
				Header = "CompileError",
				IsNumber = true,
				Read = static x => x.CompileError.ToString(CultureInfo.InvariantCulture)
			},
			new()
			{
				Header = "Score",
				IsNumber = false,
				Read = static x => x.Score
			},
			new()
			{
				Header = "Without flips",
				IsNumber = false,
				Read = static x => x.WithoutFlips
			}
		];
		#endregion

		#region Methods
		/// <summary>
		/// Prints the table.
		/// </summary>
		public static void Write(IReadOnlyList<ProjectScore> scores)
		{
			int[] widths = [.. Columns.Select(x => scores.Select(x.Read).Append(x.Header).Max(static y => y.Length))];

			Console.WriteLine();

			WriteRow(widths, [.. Columns.Select(static x => x.Header)]);

			WriteRow(widths, [.. Columns.Select(static x => new string('-', x.Header.Length))]);

			foreach (ProjectScore score in scores)
			{
				WriteRow(widths, [.. Columns.Select(x => x.Read(score))]);
			}

			Console.WriteLine();
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Prints one line of the table, numbers to the right of their columns and text to the left.
		/// </summary>
		private static void WriteRow(int[] widths, string[] cells)
		{
			IEnumerable<string> aligned = cells.Select((x, i) => Columns[i].IsNumber ? x.PadLeft(widths[i]) : x.PadRight(widths[i]));

			Console.WriteLine(string.Join(' ', aligned).TrimEnd());
		}
		#endregion
	}
}
