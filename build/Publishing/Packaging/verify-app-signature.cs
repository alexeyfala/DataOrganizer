// Pairs with Publish.md.

#:package System.CommandLine
#:include ../../Shared/ExternalTool.cs
#:include ../../Shared/Packaging/MacApp.cs
#:include ../../Shared/Packaging/PackageKind.cs
#:include ../../Shared/Packaging/PackageOptions.cs
#:include ../../Shared/ProjectProperties.cs
#:include ../../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;

Option<string> configurationOption = PackageOptions.CreateConfiguration();

RootCommand command =
[
	with("Checks the signature of the published macOS application: an Apple Silicon Mac starts no code without one."),
	configurationOption
];

command.SetAction(parseResult => VerifySignature(parseResult.GetRequiredValue(configurationOption)));

return command.Parse(args).Invoke();

static int VerifySignature(string configuration)
{
	ExternalTool.Run("codesign", "--verify", "--deep", "--strict", "--verbose=2", MacApp.Find(configuration));

	return 0;
}
