using System.Text.Json.Nodes;

namespace DataOrganizer.Build;

/// <summary>
/// Reads the json reports of Stryker.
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

	/// <summary>
	/// Reads the report of a project.
	/// </summary>
	/// <param name="projectFolder">Folder of the project in the run.</param>
	public static JsonObject Read(string projectFolder) => JsonNode.Parse(File.ReadAllText(StrykerPaths.GetJsonReportFile(projectFolder)))!.AsObject();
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
