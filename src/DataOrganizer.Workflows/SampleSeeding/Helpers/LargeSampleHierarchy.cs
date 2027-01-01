using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Shared.Constants;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Workflows.SampleSeeding.Dto;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;

namespace DataOrganizer.Workflows.SampleSeeding.Helpers;

/// <summary>
/// Objects of the virtual file system made up for trying the application on large data: deep nesting, thousands of
/// objects, thousands of files in one folder, and large texts and datasets.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Sample data for debugging, kept without tests")]
internal sealed class LargeSampleHierarchy
{
	#region Data
	/// <summary>
	/// Number of folders nested in one another in the deep branch.
	/// </summary>
	private const int DeepLevelCount = 50;

	/// <summary>
	/// Number of records of each type in the group of the dataset with one group.
	/// </summary>
	private const int GroupRecordCount = 334;

	/// <summary>
	/// Number of records in the JSON written on one line.
	/// </summary>
	private const int MinifiedRecordCount = 4000;

	/// <summary>
	/// Number of records of each type in the large dataset.
	/// </summary>
	private const int RecordCount = 3334;

	/// <summary>
	/// Start of the name of the folder of a run.
	/// </summary>
	private const string RunFolderPrefix = "Large samples";

	/// <summary>
	/// Least length of the long text, in bytes.
	/// </summary>
	private const int TextLength = 5 * 1024 * 1024;

	/// <summary>
	/// Number of folder levels under the folder of the tree branch.
	/// </summary>
	private const int TreeDepth = 3;

	/// <summary>
	/// Number of files in each folder on the last level of the tree branch.
	/// </summary>
	private const int TreeFileCount = 2;

	/// <summary>
	/// Number of subfolders in each folder of the tree branch above its last level.
	/// </summary>
	private const int TreeFolderCount = 10;

	/// <summary>
	/// Number of files in the wide folder.
	/// </summary>
	private const int WideFileCount = 2000;

	/// <summary>
	/// Contents of every file of the deep, tree and wide branches.
	/// </summary>
	private readonly byte[] _fileContents;

	/// <summary>
	/// Source of the records of the datasets.
	/// </summary>
	private readonly SampleRecords _records = new();

	/// <inheritdoc cref="SampleTree" />
	private readonly SampleTree _tree;
	#endregion

	#region Constructors
	/// <summary>
	/// Makes the contents shared by the files of the deep, tree and wide branches.
	/// </summary>
	private LargeSampleHierarchy(SampleTree tree)
	{
		_fileContents = TextDefaults
			.Encoding
			.GetBytes(SampleFaker.Create().Lorem.Sentence());

		_tree = tree;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Creates the objects of a large run in <paramref name="tree" />.
	/// </summary>
	public static SampleObjects Create(SampleTree tree) => new LargeSampleHierarchy(tree).Build();
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the C# sample repeated until the text reaches its length.
	/// </summary>
	private static string CreateLongText()
	{
		int copies = (TextLength / TextDefaults.Encoding.GetByteCount(SampleText.CSharp)) + 1;

		return string.Join(
			Environment.NewLine + Environment.NewLine,
			Enumerable.Repeat(SampleText.CSharp, copies));
	}

	/// <summary>
	/// Nests folders in one another under the folder of the deep branch and puts a file into the last of them.
	/// </summary>
	private void AddDeepContents(FolderEntity folder)
	{
		FolderEntity last = folder;

		for (int level = 1; level <= DeepLevelCount; level++)
		{
			last = _tree.AddFolder(last, $"Level {level}");
		}

		_tree.AddFile(
			last,
			"bottom.txt",
			EntityKind.File,
			_fileContents);
	}

	/// <summary>
	/// Fills the folder of large contents: a long text, a text on one line and datasets with many records.
	/// </summary>
	private void AddLargeContents(FolderEntity folder)
	{
		RecordsGroup group = _records
			.CreateGroups(1)
			.Single();

		// The records of a group are drawn all at once, so the group starts collapsed.
		group.IsExpanded = false;

		group
			.Children
			.AddRange(_records.CreateRandomRecords(GroupRecordCount));

		_tree.AddFile(
			folder,
			"Group",
			EntityKind.Dataset,
			TextDefaults.Encoding.GetBytes(SampleTree.SerializeRecords([group])));

		_tree.AddFile(
			folder,
			"large.cs",
			EntityKind.File,
			TextDefaults.Encoding.GetBytes(CreateLongText()));

		_tree.AddFile(
			folder,
			"minified.json",
			EntityKind.File,
			TextDefaults.Encoding.GetBytes(JsonSerializer.Serialize(_records.CreateValueRecords(MinifiedRecordCount))));

		_tree.AddFile(
			folder,
			"Records",
			EntityKind.Dataset,
			TextDefaults.Encoding.GetBytes(SampleTree.SerializeRecords(_records.CreateRandomRecords(RecordCount))));
	}

	/// <summary>
	/// Fills a folder of the tree branch with subfolders above the last level and with files on it.
	/// </summary>
	private void AddTreeContents(
		FolderEntity folder,
		string path,
		int level)
	{
		if (level == TreeDepth)
		{
			for (int number = 1; number <= TreeFileCount; number++)
			{
				_tree.AddFile(
					folder,
					$"File {number}.txt",
					EntityKind.File,
					_fileContents);
			}

			return;
		}

		for (int number = 1; number <= TreeFolderCount; number++)
		{
			// The name holds the path of the folder in the branch, such as 1.2.1.
			string childPath = path.Length == 0 ? $"{number}" : $"{path}.{number}";

			AddTreeContents(
				_tree.AddFolder(folder, $"Folder {childPath}"),
				childPath,
				level + 1);
		}
	}

	/// <summary>
	/// Fills the wide folder with files.
	/// </summary>
	private void AddWideContents(FolderEntity folder)
	{
		for (int number = 1; number <= WideFileCount; number++)
		{
			_tree.AddFile(
				folder,
				$"File {number}.txt",
				EntityKind.File,
				_fileContents);
		}
	}

	/// <summary>
	/// Makes the objects of the run, the folder of the run first.
	/// </summary>
	private SampleObjects Build()
	{
		FolderEntity root = _tree.AddRunFolder(RunFolderPrefix, SampleNotes.LargeRunFolder);

		AddDeepContents(_tree.AddFolder(root, "Deep"));

		AddLargeContents(_tree.AddFolder(root, "Large"));

		AddTreeContents(
			_tree.AddFolder(root, "Tree"),
			path: string.Empty,
			level: 0);

		AddWideContents(_tree.AddFolder(root, "Wide"));

		return new()
		{
			Items = _tree.Build()
		};
	}
	#endregion
}
