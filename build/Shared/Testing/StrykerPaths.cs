namespace DataOrganizer.Build;

/// <summary>
/// Files that a mutation run leaves: a folder per run, and a folder per project in it.
/// </summary>
internal static class StrykerPaths
{
	#region Properties
	/// <summary>
	/// Gets the full path of the folder of all runs; each is named by its time, so the last name is the latest run.
	/// </summary>
	public static string RunsFolder => Path.Combine(RepositoryPaths.Root, "StrykerOutput");
	#endregion

	#region Methods
	/// <summary>
	/// Returns the path of the html report of a project.
	/// </summary>
	/// <param name="projectFolder">Folder of the project in the run.</param>
	public static string GetHtmlReportFile(string projectFolder) => Path.Combine(projectFolder, "reports", "mutation-report.html");

	/// <summary>
	/// Returns the path of the json report of a project.
	/// </summary>
	/// <param name="projectFolder">Folder of the project in the run.</param>
	public static string GetJsonReportFile(string projectFolder) => Path.Combine(projectFolder, "reports", "mutation-report.json");

	/// <summary>
	/// Returns the path of the console output of Stryker for a project.
	/// </summary>
	/// <param name="projectFolder">Folder of the project in the run.</param>
	public static string GetOutputFile(string projectFolder) => Path.Combine(projectFolder, "output.log");
	#endregion
}
