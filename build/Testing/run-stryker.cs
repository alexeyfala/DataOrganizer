// Pairs with Stryker_Mutation_Testing.md.

#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs
#:include ../Shared/Testing/StrykerPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Diagnostics;
using System.Globalization;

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
		"Runs the Stryker mutation test of each project against its own unit and integration test projects and keeps its " +
		"report and console output."),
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
		StrykerPaths.RunsFolder,
		TimeProvider.System.GetLocalNow().ToString("yyyy-MM-dd.HH-mm-ss", CultureInfo.InvariantCulture));

	List<string> failed = [];

	foreach (StrykerProject project in projects)
	{
		string outputFolder = Path.Combine(runFolder, project.Name);

		Console.WriteLine($"=== {project.Name}");

		StrykerRunner.Run(project, outputFolder, concurrency);

		if (!File.Exists(StrykerPaths.GetJsonReportFile(outputFolder)))
		{
			failed.Add(project.Name);
		}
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
		/// Runs Stryker on a project against its own test projects, shows its console output and keeps it next to the
		/// reports.
		/// </summary>
		/// <remarks>
		/// Stryker starts from the folder of the project: from the root it switches to solution mode and takes every
		/// test project that depends on the project, whatever -tp says.
		/// </remarks>
		/// <param name="project">The project.</param>
		/// <param name="outputFolder">Folder of the project in the run.</param>
		/// <param name="concurrency">Number of parallel test sessions, or null for the default of Stryker.</param>
		public static void Run(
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

			Directory.CreateDirectory(outputFolder);

			// An interrupted run keeps what Stryker printed up to then.
			using StreamWriter log = new(StrykerPaths.GetOutputFile(outputFolder)) { AutoFlush = true };

			using Process process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start.");

			while (process.StandardOutput.ReadLine() is { } line)
			{
				Console.WriteLine(line);

				log.WriteLine(line);
			}

			process.WaitForExit();
		}
		#endregion
	}
}
