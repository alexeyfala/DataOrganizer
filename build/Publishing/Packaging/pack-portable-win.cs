// Pairs with Publish.md.

#:package System.CommandLine
#:include ../../Shared/ExternalTool.cs
#:include ../../Shared/Packaging/Package.cs
#:include ../../Shared/Packaging/PackageKind.cs
#:include ../../Shared/Packaging/PackageOptions.cs
#:include ../../Shared/Packaging/PortableFiles.cs
#:include ../../Shared/ProjectProperties.cs
#:include ../../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.IO.Compression;

Option<string> configurationOption = PackageOptions.CreateConfiguration();

RootCommand command =
[
	with("Packs the published portable application for Windows into a .zip in the artifacts folder."),
	configurationOption
];

command.SetAction(parseResult => PackZip(parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int PackZip(string configuration)
{
	Package package = Package.Find(PackageKind.WindowsPortable, configuration);

	FileInfo[] files = PortableFiles.Find(package, ".exe");

	package.CreateArtifactFolder();

	using (FileStream target = File.Create(package.ArtifactPath))
	{
		using ZipArchive archive = new(target, ZipArchiveMode.Create);

		foreach (FileInfo file in files)
		{
			archive.CreateEntryFromFile(file.FullName, file.Name);
		}
	}

	Console.WriteLine($"Packed {package.ArtifactPath}.");

	return 0;
}
