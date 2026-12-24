// Pairs with Publish.md.

#:package System.CommandLine
#:include ../../Shared/ExternalTool.cs
#:include ../../Shared/Packaging/MacApp.cs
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
	with("Packs the published macOS application as it is into a .zip in the artifacts folder."),
	configurationOption
];

command.SetAction(parseResult => PackApp(parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int PackApp(string configuration)
{
	Package package = Package.Find(PackageKind.MacPortable, configuration);

	string bundle = MacApp.Find(configuration);

	package.CreateArtifactFolder();

	// ditto keeps the links of the bundle. The extended attributes stay out: unzip would leave them in the bundle as ._ files,
	// which break its signature.
	ExternalTool.Run("ditto", "-c", "-k", "--norsrc", "--noextattr", "--keepParent", bundle, package.ArtifactPath);

	Console.WriteLine($"Packed {package.ArtifactPath}.");

	return 0;
}
