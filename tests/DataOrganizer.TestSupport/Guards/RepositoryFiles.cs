using DataOrganizer.TestSupport.Guards.Dto;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.TestSupport.Guards;

/// <summary>
/// The files of the repository a guard reads, located from the test output directory.
/// </summary>
public static class RepositoryFiles
{
	#region Data
	/// <summary>
	/// Folder of the programs that build and maintain the repository (file-based apps), relative to the repository root.
	/// </summary>
	public const string BuildFolder = "build";

	/// <summary>
	/// Folder of the application project, relative to the source folder.
	/// </summary>
	public const string ProjectFolder = "DataOrganizer.UI";

	/// <summary>
	/// Solution file at the repository root.
	/// </summary>
	public const string SolutionFileName = "DataOrganizerApp.slnx";

	/// <summary>
	/// Folder of the projects of the application, relative to the repository root.
	/// </summary>
	public const string SourceFolder = "src";

	/// <summary>
	/// Start of the repository-relative path, written with forward slashes, of a file of the projects of the application.
	/// </summary>
	public const string SourcePrefix = $"{SourceFolder}/";

	/// <summary>
	/// Folder of the test projects, relative to the repository root.
	/// </summary>
	public const string TestsFolder = "tests";

	/// <summary>
	/// Start of the repository-relative path, written with forward slashes, of a file of the test projects.
	/// </summary>
	public const string TestsPrefix = $"{TestsFolder}/";

	/// <summary>
	/// File of the central package versions, relative to the repository root.
	/// </summary>
	private const string PackageVersionsFileName = "Directory.Packages.props";

	/// <summary>
	/// Folders of the hand-written C# code, relative to the repository root.
	/// </summary>
	private static readonly string[] CodeFolders = [SourceFolder, TestsFolder, BuildFolder];
	#endregion

	#region Methods
	/// <summary>
	/// Reads every C# file of the application project, each paired with its path.
	/// </summary>
	public static IEnumerable<TextFile> EnumerateProjectCode()
	{
		return EnumerateProjectFiles("*.cs")
			.Select(path => new TextFile(path, File.ReadAllText(path)));
	}

	/// <summary>
	/// Parses every markup file of the application project with the line of each element, each paired with its path.
	/// </summary>
	public static IEnumerable<MarkupFile> EnumerateProjectMarkup()
	{
		return EnumerateProjectFiles("*.axaml")
			.Select(path => new MarkupFile(path, XDocument.Load(path, LoadOptions.SetLineInfo)));
	}

	/// <summary>
	/// Reads every C# file of the projects of the application, of the test projects and of the programs of the build
	/// folder, the build output left out, each paired with its repository-relative path written with forward slashes.
	/// </summary>
	public static IEnumerable<TextFile> EnumerateRepositoryCode()
	{
		return CodeFolders.SelectMany(static folder => EnumerateCode(folder).Select(x => new TextFile($"{folder}/{x.FilePath}", x.Text)));
	}

	/// <summary>
	/// Reads every file of the solution whose name matches one of the patterns, each paired with its repository-relative
	/// path written with forward slashes.
	/// </summary>
	public static IEnumerable<TextFile> EnumerateRepositoryFiles(params string[] patterns)
	{
		string root = LocateRoot();

		return EnumerateSolutionFiles()
			.Where(path => patterns.Any(pattern => FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(path))))
			.Select(path => new TextFile(path, File.ReadAllText(Path.Combine(root, path))));
	}

	/// <summary>
	/// Reads the bytes of every file of the solution, each paired with its repository-relative path written with forward
	/// slashes.
	/// </summary>
	public static IEnumerable<BinaryFile> EnumerateSolutionFileContents()
	{
		string root = LocateRoot();

		return EnumerateSolutionFiles()
			.Select(path => new BinaryFile(path, File.ReadAllBytes(Path.Combine(root, path))));
	}

	/// <summary>
	/// Lists the files of the solution: the solution file, the files it names and every file in the folders of its
	/// projects, the build output left out, as repository-relative paths written with forward slashes.
	/// </summary>
	public static IEnumerable<string> EnumerateSolutionFiles()
	{
		string root = LocateRoot();

		XDocument solution = XDocument.Load(Path.Combine(root, SolutionFileName));

		IEnumerable<string> namedFiles = solution
			.Descendants("File")
			.Select(static x => x.Attribute("Path")!.Value);

		IEnumerable<string> projectFiles = solution
			.Descendants("Project")
			.Select(static x => Path.GetDirectoryName(x.Attribute("Path")!.Value)!)
			.SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
			.Select(path => Path.GetRelativePath(root, path))
			.Where(static x => !IsBuildOutput(x))
			.Select(static x => x.Replace(Path.DirectorySeparatorChar, '/'));

		return namedFiles
			.Prepend(SolutionFileName)
			.Concat(projectFiles)
			.Distinct(StringComparer.Ordinal);
	}

	/// <summary>
	/// Reads every C# file of the projects of the application, the build output left out, each paired with its path
	/// inside the source folder, written with forward slashes.
	/// </summary>
	public static IEnumerable<TextFile> EnumerateSourceCode() => EnumerateCode(SourceFolder);

	/// <summary>
	/// Reads every C# file of the test projects, the build output left out, each paired with its path inside the tests
	/// folder, written with forward slashes.
	/// </summary>
	public static IEnumerable<TextFile> EnumerateTestCode() => EnumerateCode(TestsFolder);

	/// <summary>
	/// Tells whether a relative path lies in the build output of a project or in the results of a test run.
	/// </summary>
	public static bool IsBuildOutput(string relativePath)
	{
		return relativePath
			.Split(Path.DirectorySeparatorChar)
			.Any(static x => x is "bin" or "obj" or "TestResults");
	}

	/// <summary>
	/// Walks up from the test output directory to the folder containing the solution file.
	/// </summary>
	/// <exception cref="DirectoryNotFoundException">The tests run outside the repository.</exception>
	public static string LocateRoot()
	{
		DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);

		while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
		{
			directory = directory.Parent;
		}

		return directory?.FullName
			?? throw new DirectoryNotFoundException($"Could not locate the repository root ({SolutionFileName} not found).");
	}

	/// <summary>
	/// Reads the lines of a file given by its repository-relative path, each without its line end and outer whitespace.
	/// </summary>
	public static IEnumerable<string> ReadLines(string relativePath)
	{
		return ReadText(relativePath)
			.Split('\n')
			.Select(static x => x.Trim());
	}

	/// <summary>
	/// Reads the central version of every package, keyed by the package name.
	/// </summary>
	public static Dictionary<string, string> ReadPackageVersions()
	{
		return XDocument
			.Parse(ReadText(PackageVersionsFileName))
			.Descendants("PackageVersion")
			.ToDictionary(static x => x.Attribute("Include")!.Value, static x => x.Attribute("Version")!.Value);
	}

	/// <summary>
	/// Reads the raw text of a file given by its repository-relative path.
	/// </summary>
	public static string ReadText(string relativePath)
	{
		return File.ReadAllText(Path.Combine(LocateRoot(), relativePath));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads every C# file of a folder of the repository, the build output left out, each paired with its path inside
	/// that folder, written with forward slashes.
	/// </summary>
	private static IEnumerable<TextFile> EnumerateCode(string folder)
	{
		string root = Path.Combine(LocateRoot(), folder);

		return Directory
			.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
			.Select(path => Path.GetRelativePath(root, path))
			.Where(static x => !IsBuildOutput(x))
			.Select(x => new TextFile(x.Replace(Path.DirectorySeparatorChar, '/'), File.ReadAllText(Path.Combine(root, x))));
	}

	/// <summary>
	/// Paths of the files of the application project that match the pattern, the generated ones left out.
	/// </summary>
	private static IEnumerable<string> EnumerateProjectFiles(string searchPattern)
	{
		string root = Path.Combine(LocateRoot(), SourceFolder, ProjectFolder);

		return Directory
			.EnumerateFiles(root, searchPattern, SearchOption.AllDirectories)
			.Where(path => !IsBuildOutput(Path.GetRelativePath(root, path)));
	}
	#endregion
}
