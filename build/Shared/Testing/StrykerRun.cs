namespace DataOrganizer.Build;

/// <summary>
/// A mutation run: its folder and the folders of its projects.
/// </summary>
internal sealed class StrykerRun
{
	#region Properties
	/// <summary>
	/// Gets the full path of the folder of the run.
	/// </summary>
	public required string Folder { get; init; }

	/// <summary>
	/// Gets the full paths of the folders of the projects with a report, by name; there is at least one.
	/// </summary>
	public required IReadOnlyList<string> ReportedProjects { get; init; }

	/// <summary>
	/// Gets the full paths of the folders of the projects without a report, by name: their run failed or was interrupted.
	/// </summary>
	public required IReadOnlyList<string> UnreportedProjects { get; init; }
	#endregion

	#region Methods
	/// <summary>
	/// Finds the latest run.
	/// </summary>
	/// <exception cref="DirectoryNotFoundException">There is no run.</exception>
	/// <exception cref="FileNotFoundException">No project of the run has a report.</exception>
	public static StrykerRun FindLatest()
	{
		string[] runs = Directory.Exists(StrykerPaths.RunsFolder) ? Directory.GetDirectories(StrykerPaths.RunsFolder) : [];

		string folder = runs.Max(StringComparer.Ordinal)
			?? throw new DirectoryNotFoundException($"No mutation run in {StrykerPaths.RunsFolder}: run the mutation tests first.");

		string[] projects = [.. Directory.EnumerateDirectories(folder).Order(StringComparer.OrdinalIgnoreCase)];

		string[] reported = [.. projects.Where(static x => File.Exists(StrykerPaths.GetJsonReportFile(x)))];

		return reported.Length == 0
			? throw new FileNotFoundException($"No project of the run has a report: {folder}")
			: new StrykerRun
			{
				Folder = folder,
				ReportedProjects = reported,
				UnreportedProjects = [.. projects.Except(reported)]
			};
	}
	#endregion
}
