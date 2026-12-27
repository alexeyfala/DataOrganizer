using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that the documents and the installer projects name only programs of the build folder that exist.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class FileBasedAppReferenceTests
{
	#region Data
	/// <summary>
	/// Files that run the programs or give the commands that run them: the documents and the installer projects.
	/// </summary>
	private static readonly string[] CommandFilePatterns = ["*.md", "*.wixproj"];
	#endregion

	#region Methods
	/// <summary>
	/// Every path of a program in the documents and the installer projects, with either separator, names a program that
	/// exists.
	/// </summary>
	[Test]
	public void Named_Programs_Exist()
	{
		// Arrange
		string root = RepositoryFiles.LocateRoot();

		// Act
		ProgramReference[] references = [.. RepositoryFiles
			.EnumerateRepositoryFiles(CommandFilePatterns)
			.SelectMany(static file => ProgramPathRegex()
				.Matches(file.Text)
				.Select(x => new ProgramReference(file.FilePath, x.Groups["path"].Value.Replace('\\', '/'))))];

		string[] missing = [.. references
			.Where(x => !File.Exists(Path.Combine(root, RepositoryFiles.BuildFolder, x.ProgramPath)))
			.Select(static x => $"{x.FilePath}: {RepositoryFiles.BuildFolder}/{x.ProgramPath}")];

		// Assert
		references
			.Should()
			.NotBeEmpty();

		missing
			.Should()
			.HaveCount(0, "every program a command names must exist");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a path into the build folder that ends with a C# file, with either separator; the group holds the part
	/// after the folder.
	/// </summary>
	[GeneratedRegex($@"\b{RepositoryFiles.BuildFolder}[\\/](?<path>[\w\\/.-]+?\.cs)\b")]
	private static partial Regex ProgramPathRegex();
	#endregion

	#region Nested Types
	/// <summary>
	/// A path of a program of the build folder that a file names.
	/// </summary>
	/// <param name="FilePath">Path of the file that names the program.</param>
	/// <param name="ProgramPath">Path of the program inside the build folder, written with forward slashes.</param>
	private sealed record ProgramReference(string FilePath, string ProgramPath);
	#endregion
}
