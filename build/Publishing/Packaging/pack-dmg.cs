// Pairs with Publish.md.

#:package System.CommandLine
#:include ../../Shared/BuildProperties.cs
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
	with("Packs the published macOS application into a disk image in the artifacts folder, next to a link to Applications."),
	configurationOption
];

command.SetAction(parseResult => PackImage(parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int PackImage(string configuration)
{
	Package package = Package.Find(PackageKind.MacDmg, configuration);

	string bundle = MacApp.Find(configuration);

	package.CreateArtifactFolder();

	DirectoryInfo content = Directory.CreateTempSubdirectory("dmg-");

	try
	{
		// A copy by ditto keeps the signature of the bundle.
		ExternalTool.Run("ditto", bundle, Path.Combine(content.FullName, Path.GetFileName(bundle)));

		File.CreateSymbolicLink(Path.Combine(content.FullName, "Applications"), "/Applications");

		// The mode opens the image to every user: it would come from the temporary folder, which only its owner may read.
		ExternalTool.Run(
			"hdiutil",
			[
				"create",
				"-volname",
				BuildProperties.Read("AppDisplayName"),
				"-srcfolder",
				content.FullName,
				"-mode",
				"755",
				"-ov",
				"-format",
				"UDZO",
				package.ArtifactPath
			]);
	}
	finally
	{
		content.Delete(recursive: true);
	}

	Console.WriteLine($"Packed {package.ArtifactPath}.");

	return 0;
}
