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

Option<PackageKind> packageOption = PackageOptions.CreatePackage();

Option<string> configurationOption = PackageOptions.CreateConfiguration();

RootCommand command =
[
	with("Deletes a package of an earlier run from the artifacts folder, so that a recipe that fails leaves none behind."),
	packageOption,
	configurationOption
];

command.SetAction(parseResult => DeletePackage(parseResult.GetValue(packageOption), parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int DeletePackage(PackageKind kind, string configuration)
{
	string path = Package.Find(kind, configuration).ArtifactPath;

	if (!File.Exists(path))
	{
		Console.WriteLine($"No {path} to delete.");

		return 0;
	}

	File.Delete(path);

	Console.WriteLine($"Deleted {path}.");

	return 0;
}
