using Bogus;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Shared.Constants;
using DataOrganizer.Workflows.SampleSeeding.Dto;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace DataOrganizer.Workflows.SampleSeeding.Helpers;

/// <summary>
/// Objects of the virtual file system made up for trying the application on broken data: damaged and incorrect contents
/// and file names that Windows does not allow.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Sample data for debugging, kept without tests")]
internal sealed class BrokenSampleHierarchy
{
	#region Data
	/// <summary>
	/// Length of the binary contents of a file, in bytes.
	/// </summary>
	private const int BinaryLength = 512;

	/// <summary>
	/// Name of a file with every character that Windows refuses in a file name.
	/// </summary>
	private const string ForbiddenName = "Forbidden \" * / : < > ? \\ |.txt";

	/// <summary>
	/// Number of times the words of a file name too long for a file system repeat.
	/// </summary>
	private const int LongNameRepeats = 12;

	/// <summary>
	/// Number of records in the dataset before it is cut.
	/// </summary>
	private const int RecordCount = 20;

	/// <summary>
	/// Start of the name of the folder of a run.
	/// </summary>
	private const string RunFolderPrefix = "Broken samples";

	/// <summary>
	/// Name of a file longer than a file system allows.
	/// </summary>
	private static readonly string LongName = $"{string.Join(", ", Enumerable.Repeat("a name that goes on and on", LongNameRepeats))}.txt";

	/// <summary>
	/// Source of the made-up values of the texts.
	/// </summary>
	private readonly Faker _faker = SampleFaker.Create();

	/// <inheritdoc cref="SampleTree" />
	private readonly SampleTree _tree;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="BrokenSampleHierarchy" /> class.
	/// </summary>
	private BrokenSampleHierarchy(SampleTree tree) => _tree = tree;
	#endregion

	#region Methods
	/// <summary>
	/// Creates the objects of a broken run in <paramref name="tree" />.
	/// </summary>
	public static SampleObjects Create(SampleTree tree) => new BrokenSampleHierarchy(tree).Build();
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the first half of a text, so that a structured text breaks off unfinished.
	/// </summary>
	private static string CutInHalf(string text) => text[..(text.Length / 2)];

	/// <summary>
	/// Adds a file with a made-up text to a folder.
	/// </summary>
	private FileEntity AddTextFile(
		FolderEntity folder,
		string name,
		string note)
	{
		return _tree.AddFile(
			folder,
			name,
			EntityKind.File,
			TextDefaults.Encoding.GetBytes(SampleDocuments.CreateText(_faker)),
			note);
	}

	/// <summary>
	/// Makes the objects of the run, the folder of the run first.
	/// </summary>
	private SampleObjects Build()
	{
		FolderEntity root = _tree.AddRunFolder(
			RunFolderPrefix,
			SampleNotes.CreateBrokenRunFolder(SampleHierarchy.KeeperPassword));

		FolderEntity names = _tree.AddFolder(root, "Names");

		AddTextFile(names, LongName, SampleNotes.LongName);

		AddTextFile(names, "CON.txt", SampleNotes.DeviceName);

		AddTextFile(names, ForbiddenName, SampleNotes.ForbiddenCharacters);

		AddTextFile(names, "notes.txt.", SampleNotes.TrailingDot);

		FolderEntity keeper = _tree.AddFolder(root, "Protected", SampleNotes.Keeper);

		FileEntity damaged = AddTextFile(keeper, "letter.txt", SampleNotes.DamagedContents);

		string records = SampleTree.SerializeRecords(new SampleRecords().CreateValueRecords(RecordCount));

		_tree.AddFile(
			root,
			"Records",
			EntityKind.Dataset,
			TextDefaults.Encoding.GetBytes(CutInHalf(records)),
			SampleNotes.TruncatedRecords);

		_tree.AddFile(
			root,
			"report.txt",
			EntityKind.File,
			_faker.Random.Bytes(BinaryLength),
			SampleNotes.BinaryContents);

		return new()
		{
			DamagedFileIds = [damaged.Id],
			Items = _tree.Build(),
			KeeperIds = [keeper.Id]
		};
	}
	#endregion
}
