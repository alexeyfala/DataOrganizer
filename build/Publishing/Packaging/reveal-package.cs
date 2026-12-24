// Pairs with Publish.md.

#:package System.CommandLine
#:include ../../Shared/ExternalTool.cs
#:include ../../Shared/Packaging/Package.cs
#:include ../../Shared/Packaging/PackageKind.cs
#:include ../../Shared/Packaging/PackageOptions.cs
#:include ../../Shared/ProjectProperties.cs
#:include ../../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Diagnostics;

Option<PackageKind> packageOption = PackageOptions.CreatePackage();

Option<string> configurationOption = PackageOptions.CreateConfiguration();

RootCommand command =
[
	with("Shows a package of the artifacts folder in Explorer or Finder; on another system prints its path."),
	packageOption,
	configurationOption
];

command.SetAction(parseResult => RevealPackage(parseResult.GetValue(packageOption), parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int RevealPackage(PackageKind kind, string configuration)
{
	string path = Package.Find(kind, configuration).ArtifactPath;

	if (!File.Exists(path))
	{
		Console.Error.WriteLine($"No {path}: the package is not made.");

		return 1;
	}

	if (OperatingSystem.IsWindows())
	{
		// Explorer exits with 1 even when its window opens, so nothing waits for it.
		using Process? explorer = Process.Start("explorer.exe", $"/select,\"{path}\"");
	}
	else if (OperatingSystem.IsMacOS())
	{
		ExternalTool.Run("open", "-R", path);
	}
	else
	{
		Console.WriteLine(path);
	}

	return 0;
}
