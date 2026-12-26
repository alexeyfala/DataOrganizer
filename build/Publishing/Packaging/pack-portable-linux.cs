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
using System.Formats.Tar;
using System.IO.Compression;

// Everyone may read a license file, its owner may change it.
const UnixFileMode licenseMode = UnixFileMode.UserRead
	| UnixFileMode.UserWrite
	| UnixFileMode.GroupRead
	| UnixFileMode.OtherRead;

// Everyone may also run the application. The archive states it, so the application starts without chmod wherever the
// archive is made.
const UnixFileMode applicationMode = licenseMode
	| UnixFileMode.UserExecute
	| UnixFileMode.GroupExecute
	| UnixFileMode.OtherExecute;

Option<string> configurationOption = PackageOptions.CreateConfiguration();

RootCommand command =
[
	with("Packs the published portable application for Linux into a .tar.gz in the artifacts folder."),
	configurationOption
];

command.SetAction(parseResult => PackTar(parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int PackTar(string configuration)
{
	Package package = Package.Find(PackageKind.LinuxPortable, configuration);

	FileInfo[] files = PortableFiles.Find(package, applicationExtension: string.Empty);

	package.CreateArtifactFolder();

	using (FileStream target = File.Create(package.ArtifactPath))
	{
		using GZipStream compressed = new(target, CompressionLevel.Optimal);

		using TarWriter archive = new(compressed);

		foreach (FileInfo file in files)
		{
			using FileStream content = file.OpenRead();

			archive.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, file.Name)
			{
				DataStream = content,
				Mode = file.Name == package.Name ? applicationMode : licenseMode,
				ModificationTime = file.LastWriteTimeUtc
			});
		}
	}

	Console.WriteLine($"Packed {package.ArtifactPath}.");

	return 0;
}
