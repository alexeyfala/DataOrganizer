using System.CommandLine;

namespace DataOrganizer.Build;

/// <summary>
/// Options that the programs of the publishing recipes share.
/// </summary>
internal static class PackageOptions
{
	#region Methods
	/// <summary>
	/// Creates the option of the build configuration.
	/// </summary>
	public static Option<string> CreateConfiguration()
	{
		return new Option<string>("--configuration")
		{
			Description = "Configuration of the published project.",
			Required = true
		}.AcceptOnlyFromAmong("Release", "Debug");
	}

	/// <summary>
	/// Creates the option of the package.
	/// </summary>
	public static Option<PackageKind> CreatePackage()
	{
		return new Option<PackageKind>("--package")
		{
			Description = "Package of the recipe.",
			Required = true
		};
	}
	#endregion
}
