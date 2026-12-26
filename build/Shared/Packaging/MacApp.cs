namespace DataOrganizer.Build;

/// <summary>
/// The .app bundle that the macOS project publishes.
/// </summary>
internal static class MacApp
{
	#region Data
	/// <summary>
	/// Name of the macOS project.
	/// </summary>
	private const string Project = "DataOrganizer.MacOS";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the full path of the bundle in a build configuration, Release or Debug.
	/// </summary>
	/// <exception cref="DirectoryNotFoundException">The project is not published.</exception>
	public static string Find(string configuration)
	{
		string outputFolder = ProjectProperties.ReadFolder(Project, "OutputPath", configuration, runtime: null);

		string name = ProjectProperties.Read(Project, "ApplicationTitle", configuration, runtime: null);

		string bundle = Path.Combine(outputFolder, $"{name}.app");

		return Directory.Exists(bundle)
			? bundle
			: throw new DirectoryNotFoundException($"No {bundle}: publish the project first.");
	}
	#endregion
}
