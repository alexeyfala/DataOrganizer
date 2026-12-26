using System.Text.Json;

namespace DataOrganizer.Build;

/// <summary>
/// The log of the compiler (SARIF), which holds the rules of the analyzers and their findings in one project.
/// </summary>
internal static class CompilerLog
{
	#region Methods
	/// <summary>
	/// Gets the argument of a build that makes each of its projects write a log.
	/// </summary>
	/// <param name="folder">Full path of the folder for the logs.</param>
	public static string GetArgument(string folder)
	{
		return $"-p:CompilerLogFolder={folder}";
	}

	/// <summary>
	/// Reads the hints of a log, which the build does not print, in the form in which MSBuild prints a finding.
	/// </summary>
	/// <param name="file">Full path of the log, named after its project.</param>
	public static IEnumerable<string> ReadHints(string file)
	{
		string project = Path.GetFileNameWithoutExtension(file);

		return ReadRun(file)
			.GetProperty("results")
			.EnumerateArray()
			.Where(static x => x.GetProperty("level").ValueEquals("note") && !x.TryGetProperty("suppressions", out _))
			.Select(x => $"{ReadPlace(x)}: info {x.GetProperty("ruleId")}: {x.GetProperty("message").GetProperty("text")} [{project}]");
	}

	/// <summary>
	/// Reads the run of the compiler, the only one in a log.
	/// </summary>
	public static JsonElement ReadRun(string file)
	{
		using FileStream stream = File.OpenRead(file);

		using JsonDocument log = JsonDocument.Parse(stream);

		return log.RootElement.GetProperty("runs")[0].Clone();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the place of a finding: its file, line and column, or the compiler when it has none.
	/// </summary>
	private static string ReadPlace(JsonElement finding)
	{
		if (!finding.TryGetProperty("locations", out JsonElement locations))
		{
			return "CSC ";
		}

		JsonElement place = locations[0].GetProperty("physicalLocation");

		JsonElement start = place.GetProperty("region");

		Uri file = new(place.GetProperty("artifactLocation").GetProperty("uri").GetString()!);

		return $"{file.LocalPath}({start.GetProperty("startLine")},{start.GetProperty("startColumn")})";
	}
	#endregion
}
