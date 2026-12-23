// Pairs with Stryker_Mutation_Testing.md.

#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

Argument<string[]> projectsArgument = new("projects")
{
	Arity = ArgumentArity.ZeroOrMore,
	Description = "Names of the projects to run, as their folders are named; without names, every project that has its own test project."
};

Option<int?> concurrencyOption = new("--concurrency")
{
	Description = "Number of parallel test sessions; by default, half the logical processors."
};

RootCommand command =
[
	with(
		"Runs the Stryker mutation test of each project against its own unit and integration test projects, prints a " +
		"table of the scores and joins the reports of all projects in one."),
	projectsArgument,
	concurrencyOption
];

command.SetAction(parseResult => RunMutationTests(parseResult.GetValue(projectsArgument) ?? [], parseResult.GetValue(concurrencyOption)));

return command.Parse(args).Invoke();

static int RunMutationTests(string[] names, int? concurrency)
{
	ProjectSurvey survey = ProjectSurvey.Take(RepositoryPaths.Root);

	string? obstacle = names.Select(survey.FindObstacle).FirstOrDefault(static x => x is not null);

	if (obstacle is not null)
	{
		Console.Error.WriteLine(obstacle);

		return 1;
	}

	if (names.Length == 0 && survey.WithViews.Count > 0)
	{
		Console.WriteLine($"Skipped, as Stryker cannot build Avalonia views: {string.Join(", ", survey.WithViews)}");
	}

	if (names.Length == 0 && survey.Unreferenced.Count > 0)
	{
		Console.WriteLine($"Skipped, as their tests compile their files instead of referencing them: {string.Join(", ", survey.Unreferenced)}");
	}

	StrykerProject[] projects = [.. survey.Paired.Where(x => names.Length == 0 || names.Contains(x.Name, StringComparer.OrdinalIgnoreCase))];

	string runFolder = Path.Combine(
		RepositoryPaths.Root,
		"StrykerOutput",
		TimeProvider.System.GetLocalNow().ToString("yyyy-MM-dd.HH-mm-ss", CultureInfo.InvariantCulture));

	List<ProjectScore> scores = [];

	List<JsonObject> reports = [];

	List<string> dropped = [];

	List<string> failed = [];

	foreach (StrykerProject project in projects)
	{
		string outputFolder = Path.Combine(runFolder, project.Name);

		Console.WriteLine($"=== {project.Name}");

		IReadOnlyList<string> output = StrykerRunner.Run(project, outputFolder, concurrency);

		string reportFile = Path.Combine(outputFolder, "reports", "mutation-report.json");

		if (!File.Exists(reportFile))
		{
			failed.Add(project.Name);

			continue;
		}

		JsonObject report = JsonNode.Parse(File.ReadAllText(reportFile))!.AsObject();

		reports.Add(report);

		scores.Add(ProjectScore.Measure(project.Name, report));

		dropped.AddRange(SafeModeLog.FindDroppedMethods(output).Distinct().Select(x => $"{project.Name} - {x}"));
	}

	ScoreTable.Write(scores);

	if (dropped.Count > 0)
	{
		Console.WriteLine("Methods dropped in safe mode, to be checked by hand:");

		foreach (string method in dropped)
		{
			Console.WriteLine($"  {method}");
		}
	}

	if (reports.Count > 0 && JoinedReport.Write(reports, Path.Combine(runFolder, scores[0].Project, "reports", "mutation-report.html"), runFolder))
	{
		Console.WriteLine($"Report of all projects: {Path.Combine(runFolder, "mutation-report.html")}");
	}

	if (failed.Count > 0)
	{
		Console.Error.WriteLine($"No report, see the output above: {string.Join(", ", failed)}");

		return 1;
	}

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Joins the reports of several projects in one, as json and as html.
	/// </summary>
	internal static class JoinedReport
	{
		#region Data
		/// <summary>
		/// Text before the report in the html of Stryker.
		/// </summary>
		private const string ReportMarker = "app.report = ";

		/// <summary>
		/// Statuses of the mutants that the tests ran or could not reach: a flip among them turns Ignored.
		/// </summary>
		private static readonly string[] TestedStatuses = ["Killed", "Timeout", "Survived", "NoCoverage"];
		#endregion

		#region Methods
		/// <summary>
		/// Writes mutation-report.json and mutation-report.html of all projects into a folder, with the flips of
		/// ConfigureAwait turned Ignored; tells whether the html of Stryker still allowed it.
		/// </summary>
		/// <remarks>
		/// The html of Stryker carries its report as "app.report = &lt;json&gt;;", so the html of one project with the
		/// files of all projects shows them as folders of one tree.
		/// </remarks>
		/// <param name="reports">Reports of the projects; their flips change.</param>
		/// <param name="htmlTemplateFile">The html report of one of the projects.</param>
		/// <param name="folder">Folder of the joined report.</param>
		public static bool Write(
			IReadOnlyList<JsonObject> reports,
			string htmlTemplateFile,
			string folder)
		{
			string template = File.ReadAllText(htmlTemplateFile);

			int start = template.IndexOf(ReportMarker, StringComparison.Ordinal);

			int end = template.LastIndexOf(';', Math.Max(0, template.LastIndexOf("function updateTheme", StringComparison.Ordinal)), StringComparison.Ordinal);

			if (start < 0 || end < start)
			{
				Console.WriteLine($"WARNING: {htmlTemplateFile} no longer carries the report as '{ReportMarker}...;'; no joined report.");

				return false;
			}

			JsonObject files = [];

			JsonObject testFiles = [];

			foreach (JsonObject report in reports)
			{
				foreach (ReportedMutant mutant in MutationReports.EnumerateMutants(report).Where(static x => x.IsFlip && TestedStatuses.Contains(x.Status)))
				{
					mutant.Node["status"] = "Ignored";

					mutant.Node["statusReason"] = "A flip of ConfigureAwait, invisible to any test";
				}

				foreach (KeyValuePair<string, JsonNode?> file in report["files"]!.AsObject())
				{
					files[file.Key] = file.Value?.DeepClone();
				}

				foreach (KeyValuePair<string, JsonNode?> file in report["testFiles"]?.AsObject() ?? [])
				{
					testFiles[file.Key] = file.Value?.DeepClone();
				}
			}

			JsonObject joined = new()
			{
				["files"] = files,
				["projectRoot"] = RepositoryPaths.Root,
				["schemaVersion"] = reports[0]["schemaVersion"]?.DeepClone(),
				["testFiles"] = testFiles,
				["thresholds"] = reports[0]["thresholds"]?.DeepClone()
			};

			// The default encoder escapes < and >, so no source text can close the script element.
			string json = joined.ToJsonString();

			File.WriteAllText(Path.Combine(folder, "mutation-report.json"), json);

			File.WriteAllText(Path.Combine(folder, "mutation-report.html"), $"{template[..(start + ReportMarker.Length)]}{json}{template[end..]}");

			return true;
		}
		#endregion
	}

	/// <summary>
	/// Reads the mutants of a report of Stryker.
	/// </summary>
	internal static class MutationReports
	{
		#region Methods
		/// <summary>
		/// Enumerates the mutants of every file of a report.
		/// </summary>
		public static IEnumerable<ReportedMutant> EnumerateMutants(JsonObject report)
		{
			foreach (KeyValuePair<string, JsonNode?> file in report["files"]!.AsObject())
			{
				string[] lines = file.Value!["source"]!.GetValue<string>().Split('\n');

				foreach (JsonNode? mutant in file.Value["mutants"]!.AsArray())
				{
					yield return new ReportedMutant(mutant!.AsObject(), IsFlip(mutant, lines));
				}
			}
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Tells whether a mutant flips the flag of ConfigureAwait.
		/// </summary>
		/// <remarks>
		/// A flip of ConfigureAwait(false) to (true) changes nothing a test can see, so the second score and the joined
		/// report leave the flips out.
		/// </remarks>
		/// <param name="mutant">The mutant.</param>
		/// <param name="lines">Lines of the source of its file.</param>
		private static bool IsFlip(JsonNode mutant, string[] lines)
		{
			JsonNode start = mutant["location"]!["start"]!;

			string line = lines[start["line"]!.GetValue<int>() - 1];

			string before = line[..Math.Min(start["column"]!.GetValue<int>() - 1, line.Length)];

			return mutant["mutatorName"]!.GetValue<string>().Contains("Boolean", StringComparison.OrdinalIgnoreCase)
				&& before.TrimEnd().EndsWith("ConfigureAwait(", StringComparison.Ordinal);
		}
		#endregion
	}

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
	/// The projects of the solution as Stryker sees them: those it can run with their own test projects, and those it
	/// cannot.
	/// </summary>
	internal sealed class ProjectSurvey
	{
		#region Properties
		/// <summary>
		/// Gets the projects that Stryker can run, by name.
		/// </summary>
		public IReadOnlyList<StrykerProject> Paired { get; }

		/// <summary>
		/// Gets the names of the projects whose tests compile their files instead of referencing them.
		/// </summary>
		public IReadOnlyList<string> Unreferenced { get; }

		/// <summary>
		/// Gets the names of the projects with Avalonia views.
		/// </summary>
		public IReadOnlyList<string> WithViews { get; }
		#endregion

		#region Data
		/// <summary>
		/// Ends of the names of the own test projects of a project.
		/// </summary>
		private static readonly string[] TestSuffixes = ["UnitTests", "IntegrationTests"];
		#endregion

		#region Constructors
		/// <summary>
		/// Initializes a new instance of the <see cref="ProjectSurvey" /> class.
		/// </summary>
		private ProjectSurvey(
			IReadOnlyList<string> unreferenced,
			IReadOnlyList<string> withViews,
			IReadOnlyList<StrykerProject> paired)
		{
			Paired = paired;

			Unreferenced = unreferenced;

			WithViews = withViews;
		}
		#endregion

		#region Methods
		/// <summary>
		/// Sorts the projects of src, src/X/X.csproj each, by whether Stryker can run them against tests/X.UnitTests and
		/// tests/X.IntegrationTests, whichever exist; a project without them is left out.
		/// </summary>
		/// <param name="root">Root of the repository.</param>
		public static ProjectSurvey Take(string root)
		{
			List<StrykerProject> paired = [];

			List<string> unreferenced = [];

			List<string> withViews = [];

			foreach (DirectoryInfo folder in new DirectoryInfo(Path.Combine(root, "src")).EnumerateDirectories().OrderBy(static x => x.Name, StringComparer.OrdinalIgnoreCase))
			{
				string[] testProjects = [.. TestSuffixes
					.Select(x => Path.Combine(root, "tests", $"{folder.Name}.{x}", $"{folder.Name}.{x}.csproj"))
					.Where(File.Exists)];

				if (!File.Exists(Path.Combine(folder.FullName, $"{folder.Name}.csproj")) || testProjects.Length == 0)
				{
					continue;
				}

				if (!IsReferenced(folder.Name, testProjects))
				{
					unreferenced.Add(folder.Name);
				}
				else if (HasViews(folder))
				{
					withViews.Add(folder.Name);
				}
				else
				{
					paired.Add(new StrykerProject
					{
						Folder = folder.FullName,
						Name = folder.Name,
						TestProjects = testProjects
					});
				}
			}

			return new ProjectSurvey(
				unreferenced,
				withViews,
				paired);
		}

		/// <summary>
		/// Tells why Stryker cannot run a project, or null when it can.
		/// </summary>
		public string? FindObstacle(string name)
		{
			if (WithViews.Contains(name, StringComparer.OrdinalIgnoreCase))
			{
				return $"{name} has Avalonia views; Stryker cannot build it.";
			}

			if (Unreferenced.Contains(name, StringComparer.OrdinalIgnoreCase))
			{
				return $"{name} is compiled into its tests, not referenced by them; Stryker cannot mutate it.";
			}

			return Paired.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
				? null
				: $"{name} is not a project with its own test project.";
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Tells whether a project has Avalonia views outside its bin and obj folders.
		/// </summary>
		private static bool HasViews(DirectoryInfo folder)
		{
			return folder
				.EnumerateFiles("*.axaml", SearchOption.AllDirectories)
				.Select(x => Path.GetRelativePath(folder.FullName, x.FullName).Split(Path.DirectorySeparatorChar))
				.Any(static x => !x.Contains("bin", StringComparer.OrdinalIgnoreCase) && !x.Contains("obj", StringComparer.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Tells whether a test project references the project instead of compiling its files.
		/// </summary>
		private static bool IsReferenced(string name, string[] testProjects)
		{
			// A project file writes the path with the Windows separator on every system.
			string reference = $@"{name}\{name}.csproj";

			return testProjects.Any(x => File.ReadAllText(x).Contains(reference, StringComparison.OrdinalIgnoreCase));
		}
		#endregion
	}

	/// <summary>
	/// A mutant of a report of Stryker.
	/// </summary>
	/// <param name="Node">The mutant in the report; changes go into the report.</param>
	/// <param name="IsFlip">Whether the mutant flips the flag of ConfigureAwait.</param>
	internal sealed record ReportedMutant(JsonObject Node, bool IsFlip)
	{
		#region Properties
		/// <summary>
		/// Gets the status of the mutant, such as Killed or Survived.
		/// </summary>
		public string Status => Node["status"]!.GetValue<string>();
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
		/// Prints the table, nothing when there are no scores.
		/// </summary>
		public static void Write(IReadOnlyList<ProjectScore> scores)
		{
			if (scores.Count == 0)
			{
				return;
			}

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

	/// <summary>
	/// A project that Stryker can run, with its own test projects.
	/// </summary>
	internal sealed record StrykerProject
	{
		#region Properties
		/// <summary>
		/// Full path of the folder of the project.
		/// </summary>
		public required string Folder { get; init; }

		/// <summary>
		/// Name of the project, which its folder and project file share.
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// Full paths of its unit and integration test projects, whichever exist.
		/// </summary>
		public required IReadOnlyList<string> TestProjects { get; init; }
		#endregion
	}

	/// <summary>
	/// Runs Stryker on one project.
	/// </summary>
	internal static class StrykerRunner
	{
		#region Methods
		/// <summary>
		/// Runs Stryker on a project against its own test projects, shows its console output and gives the lines of it.
		/// </summary>
		/// <remarks>
		/// Stryker starts from the folder of the project: from the root it switches to solution mode and takes every
		/// test project that depends on the project, whatever -tp says.
		/// </remarks>
		/// <param name="project">The project.</param>
		/// <param name="outputFolder">Folder of the reports of the run.</param>
		/// <param name="concurrency">Number of parallel test sessions, or null for the default of Stryker.</param>
		public static IReadOnlyList<string> Run(
			StrykerProject project,
			string outputFolder,
			int? concurrency)
		{
			List<string> arguments = ["dotnet-stryker", "-f", Path.Combine(RepositoryPaths.Root, "stryker-config.json"), "-p", $"{project.Name}.csproj", "-O", outputFolder];

			foreach (string testProject in project.TestProjects)
			{
				arguments.AddRange(["-tp", testProject]);
			}

			if (concurrency is { } sessions)
			{
				arguments.AddRange(["-c", sessions.ToString(CultureInfo.InvariantCulture)]);
			}

			ProcessStartInfo start = new("dotnet", arguments)
			{
				RedirectStandardOutput = true,
				WorkingDirectory = project.Folder
			};

			using Process process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start.");

			List<string> output = [];

			while (process.StandardOutput.ReadLine() is { } line)
			{
				Console.WriteLine(line);

				output.Add(line);
			}

			process.WaitForExit();

			return output;
		}
		#endregion
	}
}
