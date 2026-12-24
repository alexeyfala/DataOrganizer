namespace DataOrganizer.Build;

/// <summary>
/// Files of a portable application for Windows and Linux.
/// </summary>
internal static class PortableFiles
{
	#region Data
	/// <summary>
	/// Names of the license files that go with the application.
	/// </summary>
	private static readonly string[] LicenseFiles = ["LICENSE", "NOTICE", "THIRD-PARTY-NOTICES.txt"];
	#endregion

	#region Methods
	/// <summary>
	/// Finds the published application and the license files next to it.
	/// </summary>
	/// <param name="package">Package the files go into.</param>
	/// <param name="applicationExtension">Extension of the application, empty on Linux.</param>
	/// <exception cref="FileNotFoundException">The project is not published.</exception>
	public static FileInfo[] Find(Package package, string applicationExtension)
	{
		FileInfo[] files =
		[
			new(Path.Combine(package.PublishFolder, package.Name + applicationExtension)),
			.. LicenseFiles.Select(x => new FileInfo(Path.Combine(package.PublishFolder, x)))
		];

		return files.FirstOrDefault(static x => !x.Exists) is { } missing
			? throw new FileNotFoundException($"No {missing.FullName}: publish the project first.")
			: files;
	}
	#endregion
}
