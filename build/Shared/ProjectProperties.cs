namespace DataOrganizer.Build;

/// <summary>
/// Properties of a project as MSBuild evaluates them.
/// </summary>
internal static class ProjectProperties
{
	#region Methods
	/// <summary>
	/// Reads a property of a project.
	/// </summary>
	/// <param name="project">Name of the project, as its folder is named.</param>
	/// <param name="property">Name of the property.</param>
	/// <param name="configuration">Build configuration, Release or Debug.</param>
	/// <param name="runtime">Runtime identifier; <c>null</c> when the project names its own.</param>
	public static string Read(
		string project,
		string property,
		string configuration,
		string? runtime)
	{
		string[] runtimeArguments = runtime is null ? [] : [$"-p:RuntimeIdentifier={runtime}"];

		// dotnet publish sets _IsPublishing, on which the macOS project builds for both kinds of Mac and names its folders.
		return ExternalTool.Read(
			"dotnet",
			[
				"msbuild",
				$"src/{project}/{project}.csproj",
				$"-getProperty:{property}",
				$"-p:Configuration={configuration}",
				"-p:_IsPublishing=true",
				.. runtimeArguments
			]);
	}

	/// <summary>
	/// Reads a property that names a folder and returns the full path of the folder.
	/// </summary>
	/// <param name="project">Name of the project, as its folder is named.</param>
	/// <param name="property">Name of the property, whose path starts in the folder of the project.</param>
	/// <param name="configuration">Build configuration, Release or Debug.</param>
	/// <param name="runtime">Runtime identifier; <c>null</c> when the project names its own.</param>
	public static string ReadFolder(
		string project,
		string property,
		string configuration,
		string? runtime)
	{
		string folder = Read(project, property, configuration, runtime);

		// The projects write the paths with backslashes on every system.
		return Path.Combine(RepositoryPaths.Root, "src", project, folder.Replace('\\', Path.DirectorySeparatorChar));
	}
	#endregion
}
