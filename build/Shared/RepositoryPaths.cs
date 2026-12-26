namespace DataOrganizer.Build;

/// <summary>
/// Places of the repository that the programs of build work in.
/// </summary>
internal static class RepositoryPaths
{
	#region Properties
	/// <summary>
	/// Gets the full path of the folder that takes the runs of the analyzers, a folder each, and the documents about their
	/// rules.
	/// </summary>
	public static string AnalyzersFolder => Path.Combine(Root, "Analyzers");

	/// <summary>
	/// Gets the full path of the folder that takes the packages and the other files of a release.
	/// </summary>
	public static string ArtifactsFolder => Path.Combine(Root, "artifacts");

	/// <summary>
	/// Gets the path of the program that runs, relative to the root of the repository, with a slash between folders on
	/// every system.
	/// </summary>
	public static string ProgramPath => GetRelativePath(ReadEntryPoint());

	/// <summary>
	/// Gets the full path of the root of the repository: the nearest folder above the program that holds the solution
	/// file.
	/// </summary>
	public static string Root { get; } = FindRoot();

	/// <summary>
	/// Gets the full path of the solution file.
	/// </summary>
	public static string SolutionFile => Path.Combine(Root, SolutionFileName);
	#endregion

	#region Data
	/// <summary>
	/// Name of the solution file, which lies at the root of the repository.
	/// </summary>
	private const string SolutionFileName = "DataOrganizerApp.slnx";
	#endregion

	#region Methods
	/// <summary>
	/// Gets a path relative to the root of the repository, with a slash between folders on every system.
	/// </summary>
	/// <param name="path">Full path inside the repository.</param>
	public static string GetRelativePath(string path)
	{
		return Path.GetRelativePath(Root, path).Replace('\\', '/');
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Walks up from the folder of the program to the folder that holds the solution file.
	/// </summary>
	/// <exception cref="DirectoryNotFoundException">No folder above the program holds the solution file.</exception>
	private static string FindRoot()
	{
		string program = ReadEntryPoint();

		for (DirectoryInfo? folder = new FileInfo(program).Directory; folder is not null; folder = folder.Parent)
		{
			if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
			{
				return folder.FullName;
			}
		}

		throw new DirectoryNotFoundException($"No folder above {program} holds {SolutionFileName}.");
	}

	/// <summary>
	/// Reads the full path of the program from the data that the SDK gives a file-based app.
	/// </summary>
	/// <exception cref="InvalidOperationException">The program does not run as a file-based app.</exception>
	private static string ReadEntryPoint()
	{
		return AppContext.GetData("EntryPointFilePath") as string
			?? throw new InvalidOperationException("The program does not run as a file-based app.");
	}
	#endregion
}
