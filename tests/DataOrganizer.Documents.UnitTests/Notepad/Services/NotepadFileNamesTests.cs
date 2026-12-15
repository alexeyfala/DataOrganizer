using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Helpers;
using DataOrganizer.TestSupport.Common;
using NSubstitute;
using System.IO;
using System.Linq;

namespace DataOrganizer.Documents.UnitTests.Notepad.Services;

/// <summary>
/// Tests of <see cref="NotepadFileNames" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadFileNamesTests
{
	#region Data
	/// <summary>
	/// Name of the directory the texts of the tabs live in.
	/// </summary>
	private const string NotepadFolderName = "notepad";

	/// <summary>
	/// Directory of the texts of the tabs whose path takes up most of the length a path may have.
	/// </summary>
	private static readonly string LongNotepadFolder = TestPath.Combine(new string('d', 200));

	/// <summary>
	/// Directory the texts of the tabs live in.
	/// </summary>
	private static readonly string NotepadFolder = TestPath.Combine(NotepadFolderName);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: a name whose file every file system accepts and that no other tab
	/// has is accepted.
	/// </summary>
	[TestCase("notes")]
	[TestCase("CONSOLE")]
	[TestCase("notes.")]
	[TestCase("Новый 1")]
	public void FindNameError_Accepts_A_Free_Name_Every_File_System_Accepts(string name)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string? error = sut.FindNameError(name, ["other"]);

		// Assert
		error
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: the extension of the file counts in the length of the name.
	/// </summary>
	[TestCase(251, true)]
	[TestCase(252, false)]
	public void FindNameError_Counts_The_Extension_In_The_Length_Of_The_Name(int length, bool isAccepted)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			// In the root the path keeps within its limit, so only the length of the name counts.
			appEnvironment
				.NotepadDirectoryPath
				.Returns(TestPath.Root);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string? error = sut.FindNameError(new string('n', length), []);

		// Assert
		(error is null)
			.Should()
			.Be(isAccepted);
	}

	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: the path of the folder of the notepad counts in the length of the
	/// path of the file.
	/// </summary>
	[TestCase(0, true)]
	[TestCase(1, false)]
	public void FindNameError_Counts_The_Folder_In_The_Length_Of_The_Path(int excess, bool isAccepted)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(LongNotepadFolder);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		string name = new('n', FileNameRules.MaxPathLength - Path.Combine(LongNotepadFolder, ".txt").Length + excess);

		// Act
		string? error = sut.FindNameError(name, []);

		// Assert
		(error is null)
			.Should()
			.Be(isAccepted);
	}

	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: the error of a forbidden character names every character a
	/// keyboard types that a name cannot hold.
	/// </summary>
	[Test]
	public void FindNameError_Names_The_Forbidden_Characters()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string? error = sut.FindNameError("no:tes", []);

		// Assert
		error
			.Should()
			.ContainAll(FileNameRules.PrintableForbiddenChars.Select(x => x.ToString()));
	}

	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: a name another tab has, in any case, is rejected.
	/// </summary>
	[TestCase("notes", "notes")]
	[TestCase("NOTES", "notes")]
	[TestCase("Новый 1", "новый 1")]
	public void FindNameError_Rejects_A_Name_Another_Tab_Has(string name, string otherName)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string? error = sut.FindNameError(name, ["other", otherName]);

		// Assert
		error
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: a name with white space of any kind at an edge is rejected.
	/// </summary>
	[TestCase(" notes")]
	[TestCase("notes ")]
	[TestCase("notes ")]
	[TestCase("　notes")]
	[TestCase(" ")]
	public void FindNameError_Rejects_White_Space_At_The_Edges(string name)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string? error = sut.FindNameError(name, []);

		// Assert
		error
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="NotepadFileNames.FindNameError" />: each rule a name breaks has an error of its own.
	/// </summary>
	[Test]
	public void FindNameError_Tells_The_Broken_Rules_Apart()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);
		});

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		string[] names =
		[
			" notes",
			"no:tes",
			"CON",
			new string('n', 252),
			"taken"
		];

		// Act
		string?[] errors = [.. names.Select(x => sut.FindNameError(x, ["taken"]))];

		// Assert
		errors
			.Should()
			.NotContainNulls()
			.And
			.OnlyHaveUniqueItems();
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetFileName" />: the file of a tab is named after the tab, with the extension of a
	/// text.
	/// </summary>
	[Test]
	public void GetFileName_Adds_The_Extension_Of_A_Text()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string fileName = sut.GetFileName("notes. draft");

		// Assert
		fileName
			.Should()
			.Be("notes. draft.txt");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNames" />: a name that differs from the name of its file gives way to the names of
	/// the files in any case.
	/// </summary>
	[Test]
	public void GetNames_Compares_The_Names_In_Any_Case()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string[] names = sut.GetNames([" Notes.txt", "notes.txt"]);

		// Assert
		names
			.Should()
			.Equal("Notes (2)", "notes");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNames" />: a file with the extension in another case is to be renamed, so its name
	/// gives way to the name of a file that is not.
	/// </summary>
	[Test]
	public void GetNames_Counts_The_Extension_In_Another_Case_As_A_Change()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string[] names = sut.GetNames(["notes.TXT", "notes.txt"]);

		// Assert
		names
			.Should()
			.Equal("notes (2)", "notes");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNames" />: a file without a name gets the name of a new tab that no other file
	/// has.
	/// </summary>
	[Test]
	public void GetNames_Gives_A_File_Without_A_Name_A_New_Name()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// The name of the first new tab without its number 1.
		string prefix = sut.GetNewName([])[..^1];

		// Act
		string[] names = sut.GetNames([".txt", " .txt", $"{prefix}1.txt"]);

		// Assert
		names
			.Should()
			.Equal($"{prefix}2", $"{prefix}3", $"{prefix}1");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNames" />: a file named after its tab keeps its name, and a name taken from another
	/// file gets the smallest free number.
	/// </summary>
	[Test]
	public void GetNames_Keeps_The_Name_Of_A_File_Named_After_Its_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string[] names = sut.GetNames([" notes.txt", "notes (2).txt", "notes.txt"]);

		// Assert
		names
			.Should()
			.Equal("notes (3)", "notes (2)", "notes");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNames" />: files named after their tabs keep their names, even when the names
	/// differ only in case.
	/// </summary>
	[Test]
	public void GetNames_Keeps_The_Names_Of_Files_Named_After_Their_Tabs_In_Any_Case()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string[] names = sut.GetNames(["Notes.txt", "notes.txt"]);

		// Assert
		names
			.Should()
			.Equal("Notes", "notes");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNames" />: the name of a tab is the name of its file without the extension and the
	/// white space at the edges.
	/// </summary>
	[Test]
	public void GetNames_Takes_The_Name_Of_The_File_Without_The_Extension_And_The_Edge_White_Space()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		string[] names = sut.GetNames(["notes.txt", "a.b.txt", " plan　.txt"]);

		// Assert
		names
			.Should()
			.Equal("notes", "a.b", "plan");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNewName" />: the names of other tabs are compared in any case.
	/// </summary>
	[Test]
	public void GetNewName_Compares_The_Names_In_Any_Case()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// The name of the first new tab without its number 1.
		string prefix = sut.GetNewName([])[..^1];

		// Act
		string name = sut.GetNewName([$"{prefix.ToUpperInvariant()}1"]);

		// Assert
		name
			.Should()
			.Be($"{prefix}2");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.GetNewName" />: a new tab takes the smallest number no other tab has.
	/// </summary>
	[TestCase(new int[0], 1)]
	[TestCase(new[] { 2 }, 1)]
	[TestCase(new[] { 1, 3 }, 2)]
	[TestCase(new[] { 1, 2 }, 3)]
	public void GetNewName_Takes_The_Smallest_Free_Number(int[] takenNumbers, int number)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// The name of the first new tab without its number 1.
		string prefix = sut.GetNewName([])[..^1];

		// Act
		string name = sut.GetNewName([.. takenNumbers.Select(x => $"{prefix}{x}"), "notes"]);

		// Assert
		name
			.Should()
			.Be($"{prefix}{number}");
	}

	/// <summary>
	/// <see cref="NotepadFileNames.IsNotepadFile" />: a file is a text of the notepad when its extension is <c>.txt</c>
	/// in any case.
	/// </summary>
	[TestCase("notes.txt", true)]
	[TestCase("notes.TXT", true)]
	[TestCase("notes.tXt", true)]
	[TestCase(".txt", true)]
	[TestCase("notes", false)]
	[TestCase("txt", false)]
	[TestCase("notes.md", false)]
	[TestCase("notes.text", false)]
	[TestCase("notes.txt.tmp", false)]
	public void IsNotepadFile_Takes_The_Extension_Of_A_Text_In_Any_Case(string fileName, bool isNotepadFile)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		NotepadFileNames sut = mock.Create<NotepadFileNames>();

		// Act
		bool result = sut.IsNotepadFile(fileName);

		// Assert
		result
			.Should()
			.Be(isNotepadFile);
	}
	#endregion
}
