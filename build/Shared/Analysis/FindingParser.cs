using System.Globalization;
using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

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
