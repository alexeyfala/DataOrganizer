namespace DataOrganizer.Build;

/// <summary>
/// A package the publishing recipes make: its file in the artifacts folder and the published files it is made of.
/// </summary>
internal sealed class Package
{
	#region Properties
	/// <summary>
	/// Gets the full path of the package in the artifacts folder.
	/// </summary>
	public string ArtifactPath => Path.Combine(RepositoryPaths.Root, "artifacts", Name + Extension);

	/// <summary>
	/// Gets the extension of the package, with its dot.
	/// </summary>
	public required string Extension { get; init; }

	/// <summary>
	/// Gets the file name of the package without its extension.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Gets the full path of the folder that dotnet publish fills.
	/// </summary>
	public required string PublishFolder { get; init; }
	#endregion

	#region Methods
	/// <summary>
	/// Finds the package of a kind in a build configuration, Release or Debug.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">The kind has no package.</exception>
	public static Package Find(PackageKind kind, string configuration)
	{
		return kind switch
		{
			PackageKind.WindowsPortable => Read("DataOrganizer.Desktop", "win-x64", "PortableName", ".zip", configuration),
			PackageKind.LinuxPortable => Read("DataOrganizer.Desktop", "linux-x64", "PortableName", ".tar.gz", configuration),
			PackageKind.MacPortable => Read("DataOrganizer.MacOS", null, "MacPortableName", ".zip", configuration),
			PackageKind.MacDmg => Read("DataOrganizer.MacOS", null, "MacInstallerName", ".dmg", configuration),
			PackageKind.MacPkg => Read("DataOrganizer.MacOS", null, "MacInstallerName", ".pkg", configuration),
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
		};
	}

	/// <summary>
	/// Creates the artifacts folder when it is missing.
	/// </summary>
	public void CreateArtifactFolder() => Directory.CreateDirectory(Path.GetDirectoryName(ArtifactPath)!);
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the names of a package from its project.
	/// </summary>
	private static Package Read(
		string project,
		string? runtime,
		string nameProperty,
		string extension,
		string configuration)
	{
		return new Package
		{
			Extension = extension,
			Name = ProjectProperties.Read(project, nameProperty, configuration, runtime),
			PublishFolder = ProjectProperties.ReadFolder(project, "PublishDir", configuration, runtime)
		};
	}
	#endregion
}
