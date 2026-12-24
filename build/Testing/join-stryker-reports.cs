// Pairs with Stryker_Mutation_Testing.md.

#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs
#:include ../Shared/Testing/MutationReports.cs
#:include ../Shared/Testing/ReportedMutant.cs
#:include ../Shared/Testing/StrykerPaths.cs
#:include ../Shared/Testing/StrykerRun.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Text.Json.Nodes;

RootCommand command =
[
	with("Joins the reports of the latest mutation run in one, as json and as html.")
];

command.SetAction(static _ => JoinReports());

return command.Parse(args).Invoke();

static int JoinReports()
{
	StrykerRun run = StrykerRun.FindLatest();

	string report = JoinedReport.Write(
		[.. run.ReportedProjects.Select(MutationReports.Read)],
		StrykerPaths.GetHtmlReportFile(run.ReportedProjects[0]),
		run.Folder);

	Console.WriteLine($"Projects joined: {run.ReportedProjects.Count}. Report: {report}");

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
		/// ConfigureAwait turned Ignored, and returns the path of the html.
		/// </summary>
		/// <remarks>
		/// The html of Stryker carries its report as "app.report = &lt;json&gt;;", so the html of one project with the
		/// files of all projects shows them as folders of one tree.
		/// </remarks>
		/// <param name="reports">Reports of the projects; their flips change.</param>
		/// <param name="htmlTemplateFile">The html report of one of the projects.</param>
		/// <param name="folder">Folder of the joined report.</param>
		/// <exception cref="InvalidDataException">The html of Stryker carries its report in another way.</exception>
		public static string Write(
			IReadOnlyList<JsonObject> reports,
			string htmlTemplateFile,
			string folder)
		{
			string template = File.ReadAllText(htmlTemplateFile);

			int start = template.IndexOf(ReportMarker, StringComparison.Ordinal);

			int end = template.LastIndexOf(';', Math.Max(0, template.LastIndexOf("function updateTheme", StringComparison.Ordinal)), StringComparison.Ordinal);

			if (start < 0 || end < start)
			{
				throw new InvalidDataException($"{htmlTemplateFile} no longer carries the report as '{ReportMarker}...;'.");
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

			string htmlFile = Path.Combine(folder, "mutation-report.html");

			File.WriteAllText(htmlFile, $"{template[..(start + ReportMarker.Length)]}{json}{template[end..]}");

			return htmlFile;
		}
		#endregion
	}
}
