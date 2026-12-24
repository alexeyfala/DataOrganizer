using System.Globalization;

namespace DataOrganizer.Build;

/// <summary>
/// A run of the analyzers, with a folder of its own named by its time.
/// </summary>
/// <param name="Folder">Full path of the folder of the run.</param>
internal sealed record AnalyzerRun(string Folder)
{
	#region Properties
	/// <summary>
	/// Gets the full path of the output of the builds and of dotnet format; a run that failed or was interrupted leaves
	/// none.
	/// </summary>
	public string OutputFile => Path.Combine(Folder, "output.log");

	/// <summary>
	/// Gets the full path of the folder of all runs; the last name is the latest run.
	/// </summary>
	private static string RunsFolder => Path.Combine(RepositoryPaths.Root, "Analyzers");
	#endregion

	#region Methods
	/// <summary>
	/// Starts a run: creates its folder.
	/// </summary>
	public static AnalyzerRun Create()
	{
		string name = TimeProvider.System.GetLocalNow().ToString("yyyy-MM-dd.HH-mm-ss", CultureInfo.InvariantCulture);

		return new AnalyzerRun(Directory.CreateDirectory(Path.Combine(RunsFolder, name)).FullName);
	}

	/// <summary>
	/// Finds the latest run.
	/// </summary>
	/// <exception cref="DirectoryNotFoundException">There is no run.</exception>
	/// <exception cref="FileNotFoundException">The run has no output.</exception>
	public static AnalyzerRun FindLatest()
	{
		string[] folders = Directory.Exists(RunsFolder) ? Directory.GetDirectories(RunsFolder) : [];

		string folder = folders.Max(StringComparer.Ordinal)
			?? throw new DirectoryNotFoundException($"No run in {RunsFolder}: run the analyzers first.");

		AnalyzerRun run = new(folder);

		return File.Exists(run.OutputFile)
			? run
			: throw new FileNotFoundException($"No {run.OutputFile}: the latest run failed or was interrupted.");
	}
	#endregion
}
