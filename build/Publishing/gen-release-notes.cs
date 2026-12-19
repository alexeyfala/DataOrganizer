// Pairs with GitHub_Release.md.

#:package System.CommandLine
#:include ../Shared/BuildProperties.cs
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Text;

RootCommand command =
[
	with(
		"Writes the GitHub release notes of the version of the application from their template, then prints the tag " +
		"and the title of the release.")
];

command.SetAction(static _ => WriteReleaseNotes());

return command.Parse(args).Invoke();

static int WriteReleaseNotes()
{
	string version = BuildProperties.Read("AppVersion");

	string appName = BuildProperties.Read("AppDisplayName");

	string template = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "docs", "Publishing", "release-notes.template.md"));

	string notes = template
		.Replace("{version}", version, StringComparison.OrdinalIgnoreCase)
		.Replace("\r\n", "\n", StringComparison.Ordinal)
		.Replace('\r', '\n')
		.Replace("\n", "\r\n", StringComparison.Ordinal);

	string output = Path.Combine(RepositoryPaths.Root, "artifacts", "release-notes.md");

	Directory.CreateDirectory(Path.GetDirectoryName(output)!);

	File.WriteAllText(output, notes, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

	Console.WriteLine($"Wrote {output}");

	Console.WriteLine($"Tag:   v{version}");

	Console.WriteLine($"Title: {appName} {version}");

	return 0;
}
