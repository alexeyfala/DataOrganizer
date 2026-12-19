namespace DataOrganizer.Build;

/// <summary>
/// Places of the repository that the programs of build work in.
/// </summary>
internal static class RepositoryPaths
{
	#region Properties
	/// <summary>
	/// Gets the full path of the root of the repository: the nearest folder above the program that holds the solution
	/// file.
	/// </summary>
	public static string Root { get; } = FindRoot();
	#endregion

	#region Data
	/// <summary>
	/// Name of the solution file, which lies at the root of the repository.
	/// </summary>
	private const string SolutionFileName = "DataOrganizerApp.slnx";
	#endregion

	#region Helpers
	/// <summary>
	/// Walks up from the folder of the program to the folder that holds the solution file.
	/// </summary>
	/// <exception cref="InvalidOperationException">The program does not run as a file-based app.</exception>
	/// <exception cref="DirectoryNotFoundException">No folder above the program holds the solution file.</exception>
	private static string FindRoot()
	{
		string program = AppContext.GetData("EntryPointFileDirectoryPath") as string
			?? throw new InvalidOperationException("The program does not run as a file-based app.");

		for (DirectoryInfo? folder = new(program); folder is not null; folder = folder.Parent)
		{
			if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
			{
				return folder.FullName;
			}
		}

		throw new DirectoryNotFoundException($"No folder above {program} holds {SolutionFileName}.");
	}
	#endregion
}
