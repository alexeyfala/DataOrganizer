using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.Guards.Solution;

/// <summary>
/// Guards that the solution files reference describes every file it covers and links only files that exist.
/// </summary>
[Guard]
[TestFixture]
internal sealed class SolutionFilesReferenceTests
{
	#region Data
	/// <summary>
	/// The reference itself, relative to the repository root.
	/// </summary>
	private const string ReferenceFilePath = $"{ReferenceFolderPath}/Solution_Files.md";

	/// <summary>
	/// Folder the reference lives in; the links within it are relative to this folder.
	/// </summary>
	private const string ReferenceFolderPath = "docs";

	/// <summary>
	/// Folders whose files are read from disk in addition to the solution file.
	/// </summary>
	private static readonly string[] CoveredDiskFolders = ["docs"];

	/// <summary>
	/// Virtual folders of the solution file whose files the reference covers.
	/// </summary>
	private static readonly string[] CoveredSolutionFolders = ["/build/", "/docs/", "/Solution Items/", "/src/", "/tests/"];

	/// <summary>
	/// Folders described as a whole, so their files need no individual mention.
	/// </summary>
	private static readonly string[] FoldersDescribedAsGroup = [$"{RepositoryFiles.BuildFolder}/Shared", "docs/Images"];
	#endregion

	#region Methods
	/// <summary>
	/// Every link of the reference to a file of the repository leads to a file that exists.
	/// </summary>
	[Test]
	public void SolutionFilesReference_Links_Only_Existing_Files()
	{
		// Arrange
		string folder = Path.Combine(RepositoryFiles.LocateRoot(), ReferenceFolderPath);

		// Act
		string[] links =
		[
			.. Markdown
				.Parse(RepositoryFiles.ReadText(ReferenceFilePath))
				.Descendants<LinkInline>()
				.Select(static x => x.Url!)
				.Where(static x => !Uri.TryCreate(x, UriKind.Absolute, out _))
		];

		string[] missing = [.. links.Where(x => !File.Exists(Path.Combine(folder, x)))];

		// Assert
		links
			.Should()
			.NotBeEmpty();

		missing
			.Should()
			.HaveCount(0, $"{ReferenceFilePath} must link only files that exist");
	}

	/// <summary>
	/// Every file the reference covers is named in it.
	/// </summary>
	[Test]
	public void SolutionFilesReference_Mentions_Every_Covered_File()
	{
		// Arrange
		string reference = RepositoryFiles.ReadText(ReferenceFilePath);

		// Act
		IEnumerable<string> undocumented = [.. CollectCoveredFiles().Where(path => !IsMentioned(path, reference))];

		// Assert
		undocumented
			.Should()
			.HaveCount(0, $"{ReferenceFilePath} must link every file it covers");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Collects the repository-relative paths of the files the reference covers.
	/// </summary>
	private static IEnumerable<string> CollectCoveredFiles()
	{
		string root = RepositoryFiles.LocateRoot();

		IEnumerable<string> diskFiles = CoveredDiskFolders
			.SelectMany(folder => EnumerateFolderFiles(root, folder));

		return ReadSolutionFilePaths(root)
			.Concat(diskFiles)
			.Where(path => !IsDescribedAsGroup(path))
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.Order(StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Enumerates the files of a repository folder, including nested ones.
	/// </summary>
	private static IEnumerable<string> EnumerateFolderFiles(string root, string folder)
	{
		return Directory
			.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories)
			.Select(path => Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/'));
	}

	/// <summary>
	/// Tells whether a file belongs to a folder the reference describes as a whole.
	/// </summary>
	private static bool IsDescribedAsGroup(string path)
	{
		return FoldersDescribedAsGroup.Any(folder => path.StartsWith($"{folder}/", StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>
	/// Tells whether the reference carries a link to the file. A bare mention of the name is not
	/// enough: the name alone also appears in the prose around an entry.
	/// </summary>
	private static bool IsMentioned(string path, string reference)
	{
		string target = path.StartsWith($"{ReferenceFolderPath}/", StringComparison.OrdinalIgnoreCase)
			? path[(ReferenceFolderPath.Length + 1)..]
			: $"../{path}";

		return reference.Contains($"]({target})", StringComparison.Ordinal);
	}

	/// <summary>
	/// Reads the file paths listed in the covered virtual folders of the solution file.
	/// </summary>
	private static IEnumerable<string> ReadSolutionFilePaths(string root)
	{
		return XDocument
			.Load(Path.Combine(root, RepositoryFiles.SolutionFileName))
			.Descendants("Folder")
			.Where(folder => CoveredSolutionFolders.Any(covered => folder.Attribute("Name")!.Value.StartsWith(covered, StringComparison.Ordinal)))
			.Elements("File")
			.Select(file => file.Attribute("Path")!.Value);
	}
	#endregion
}
