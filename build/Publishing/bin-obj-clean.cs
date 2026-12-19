// Pairs with Publish.md.

#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;

RootCommand command =
[
	with(
		"Deletes the bin and obj folders of every project in src and tests, for a build from scratch. Close Visual " +
		"Studio first: it holds files in bin and creates obj again.")
];

command.SetAction(static _ => DeleteBuildOutput());

return command.Parse(args).Invoke();

static int DeleteBuildOutput()
{
	string[] groups = ["src", "tests"];

	string[] outputs = ["bin", "obj"];

	int deleted = 0;

	foreach (string project in groups.SelectMany(static x => Directory.EnumerateDirectories(Path.Combine(RepositoryPaths.Root, x))))
	{
		foreach (string output in outputs)
		{
			DirectoryInfo folder = new(Path.Combine(project, output));

			if (!folder.Exists)
			{
				continue;
			}

			// Directory.Delete stops at a read-only file, such as one a package brings into bin.
			foreach (FileInfo file in folder.EnumerateFiles("*", SearchOption.AllDirectories).Where(static x => x.IsReadOnly))
			{
				file.IsReadOnly = false;
			}

			folder.Delete(recursive: true);

			deleted++;
		}
	}

	Console.WriteLine($"Deleted {deleted} bin and obj folders in src and tests.");

	return 0;
}
