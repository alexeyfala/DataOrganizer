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

Option<string> configurationOption = PackageOptions.CreateConfiguration();

RootCommand command =
[
	with("Puts the macOS installer that dotnet publish made into the artifacts folder under its release name."),
	configurationOption
];

command.SetAction(parseResult => PackInstaller(parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int PackInstaller(string configuration)
{
	Package package = Package.Find(PackageKind.MacPkg, configuration);

	string[] installers = Directory.Exists(package.PublishFolder) ? Directory.GetFiles(package.PublishFolder, "*.pkg") : [];

	if (installers.Length != 1)
	{
		Console.Error.WriteLine($"{package.PublishFolder} must hold one .pkg, but holds {installers.Length}: publish the project first.");

		return 1;
	}

	package.CreateArtifactFolder();

	File.Copy(installers[0], package.ArtifactPath, overwrite: true);

	Console.WriteLine($"Packed {package.ArtifactPath}.");

	return 0;
}
