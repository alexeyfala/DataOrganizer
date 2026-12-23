using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.TestSupport.Common;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.IO;
using System.IO.Abstractions;
using Testably.Abstractions.Testing;

namespace DataOrganizer.Documents.UnitTests.Notepad.Services;

/// <summary>
/// Tests of <see cref="NotepadTextFiles" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadTextFilesTests
{
	#region Data
	/// <summary>
	/// Name of the directory the texts of the tabs live in.
	/// </summary>
	private const string NotepadFolderName = "notepad";

	/// <summary>
	/// Path of a file outside the directory of the texts that a link points to.
	/// </summary>
	private static readonly string LinkTargetPath = TestPath.Combine("target.txt");

	/// <summary>
	/// Directory the texts of the tabs live in.
	/// </summary>
	private static readonly string NotepadFolder = TestPath.Combine(NotepadFolderName);

	/// <summary>
	/// Path of the text of the tab «notes».
	/// </summary>
	private static readonly string NotesTextPath = TestPath.Combine(NotepadFolderName, "notes.txt");

	/// <summary>
	/// Path of the text of the tab «plan».
	/// </summary>
	private static readonly string PlanTextPath = TestPath.Combine(NotepadFolderName, "plan.txt");
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="NotepadTextFiles.Erase" />: a tab without a file of its text has nothing to erase.
	/// </summary>
	[Test]
	public void Erase_Leaves_A_Missing_File_Alone()
	{
		// Arrange
		IFileEraser fileEraser = Substitute.For<IFileEraser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileEraser);

			// One file system for all the services, as they share one disk in the app.
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		sut.Erase("notes.txt");

		// Assert
		fileEraser
			.DidNotReceive()
			.EraseAndDeleteFile(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Erase" />: a symbolic link is not erased, as the erasure would write into the file it points
	/// to.
	/// </summary>
	[Test]
	public void Erase_Leaves_A_Symbolic_Link_Alone()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(LinkTargetPath, [1, 2, 3]);

		files
			.File
			.CreateSymbolicLink(NotesTextPath, LinkTargetPath);

		IFileEraser fileEraser = Substitute.For<IFileEraser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileEraser);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		sut.Erase("notes.txt");

		// Assert
		fileEraser
			.DidNotReceive()
			.EraseAndDeleteFile(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Erase" />: the file of the text of the tab goes away.
	/// </summary>
	[Test]
	public void Erase_Takes_The_File_Of_The_Text_Away()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<AtomicFileWriter>()
				.As<IAtomicFileWriter>();

			builder
				.RegisterType<FileEraser>()
				.As<IFileEraser>();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		sut.Erase("notes.txt");

		// Assert
		files.File.Exists(NotesTextPath)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.FindFileNames" />: a folder that is not there is not searched.
	/// </summary>
	[Test]
	public void FindFileNames_Does_Not_Search_A_Missing_Folder()
	{
		// Arrange
		MockFileSystem files = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		sut.FindFileNames();

		// Assert
		files.Statistics.Directory.Methods
			.Should()
			.NotContain(x => x.Name == nameof(IDirectory.EnumerateFiles));
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.FindFileNames" />: a hidden text is listed, so hiding a file does not hide its text.
	/// </summary>
	[Test]
	public void FindFileNames_Lists_A_Hidden_Text()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		files
			.File
			.SetAttributes(NotesTextPath, FileAttributes.Hidden);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileFilter>();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		string[] result = sut.FindFileNames();

		// Assert
		result
			.Should()
			.Equal("notes.txt");
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.FindFileNames" />: a folder that cannot be searched holds no text.
	/// </summary>
	[Test]
	public void FindFileNames_Returns_Nothing_When_The_Folder_Cannot_Be_Read()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			IFileSystem fileSystem = Substitute.For<IFileSystem>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			// The mock cannot fail the listing of a folder, so the folder is faked: it exists, and listing it fails.
			fileSystem
				.Directory
				.Exists(NotepadFolder)
				.Returns(true);

			fileSystem
				.Directory
				.EnumerateFiles(NotepadFolder)
				.Throws(new IOException());

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileSystem);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		string[] result = sut.FindFileNames();

		// Assert
		result
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.FindFileNames" />: the files with the extension of a text in any case are the texts of
	/// the tabs, and no other file is.
	/// </summary>
	[Test]
	public void FindFileNames_Returns_The_Texts_With_The_Extension_In_Any_Case()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		foreach (string name in new[] { "notes.txt", "Plan.TXT", "a.tXt", ".txt", "notes.txt.tmp", "4.json", "readme" })
		{
			files
				.File
				.WriteAllBytes(Path.Combine(NotepadFolder, name), []);
		}

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileFilter>();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		string[] result = sut.FindFileNames();

		// Assert
		result
			.Should()
			.BeEquivalentTo("notes.txt", "Plan.TXT", "a.tXt", ".txt");
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.IsLink" />: a file of a text is no link.
	/// </summary>
	[Test]
	public void IsLink_Is_False_For_A_File()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		bool result = sut.IsLink("notes.txt");

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.IsLink" />: a symbolic link to a file outside the directory of the texts is found.
	/// </summary>
	[Test]
	public void IsLink_Is_True_For_A_Symbolic_Link()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(LinkTargetPath, [1, 2, 3]);

		files
			.File
			.CreateSymbolicLink(NotesTextPath, LinkTargetPath);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		bool result = sut.IsLink("notes.txt");

		// Assert
		result
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Read" />: a tab without a file has an empty text, not a text that cannot be read.
	/// </summary>
	[Test]
	public void Read_Returns_No_Bytes_For_A_Tab_Without_A_File()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			// One file system for all the services, as they share one disk in the app.
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		byte[]? result = sut.Read("notes.txt");

		// Assert
		result
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Read" />: a file that cannot be read gives no bytes at all.
	/// </summary>
	[Test]
	public void Read_Returns_Nothing_When_The_Text_Cannot_Be_Read()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		// Another program keeps the file to itself.
		using FileSystemStream holder = files
			.File
			.Open(
				NotesTextPath,
				FileMode.Open,
				FileAccess.ReadWrite,
				FileShare.None);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		byte[]? result = sut.Read("notes.txt");

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Read" />: the bytes of the file of the text come back as they are.
	/// </summary>
	[Test]
	public void Read_Returns_The_Bytes_Of_The_Text()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		byte[]? result = sut.Read("notes.txt");

		// Assert
		result
			.Should()
			.Equal(1, 2, 3);
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Rename" />: the text moves to the file of the new name.
	/// </summary>
	[Test]
	public void Rename_Gives_The_File_The_New_Name()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		bool result = sut.Rename("notes.txt", "plan.txt");

		// Assert
		result
			.Should()
			.BeTrue();

		files.File.Exists(NotesTextPath)
			.Should()
			.BeFalse();

		files.File.ReadAllBytes(PlanTextPath)
			.Should()
			.Equal(1, 2, 3);
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Rename" />: a name another file has is not taken from it, and both texts stay.
	/// </summary>
	[Test]
	public void Rename_Keeps_Both_Files_When_The_New_Name_Is_Taken()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		files
			.File
			.WriteAllBytes(PlanTextPath, [4, 5, 6]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		bool result = sut.Rename("notes.txt", "plan.txt");

		// Assert
		result
			.Should()
			.BeFalse();

		files.File.ReadAllBytes(NotesTextPath)
			.Should()
			.Equal(1, 2, 3);

		files.File.ReadAllBytes(PlanTextPath)
			.Should()
			.Equal(4, 5, 6);
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Write" />: the bytes take the place of the file of the text at once, so a write cut short
	/// leaves the old text.
	/// </summary>
	[Test]
	public void Write_Puts_The_Bytes_In_Place_Atomically()
	{
		// Arrange
		MockFileSystem files = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<AtomicFileWriter>()
				.As<IAtomicFileWriter>();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		bool result = sut.Write("notes.txt", [4, 5, 6]);

		// Assert
		result
			.Should()
			.BeTrue();

		files.Statistics.File.Methods
			.Should()
			.ContainSingle(x => x.Name == nameof(IFile.Move) && x.Parameters[1].Is(NotesTextPath));

		files.File.ReadAllBytes(NotesTextPath)
			.Should()
			.Equal(4, 5, 6);
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Write" />: a write that fails says so instead of throwing.
	/// </summary>
	[Test]
	public void Write_Returns_False_When_The_Text_Cannot_Be_Written()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			IAtomicFileWriter atomicFileWriter = Substitute.For<IAtomicFileWriter>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			atomicFileWriter
				.When(x => x.WriteAllBytes(NotesTextPath, Arg.Any<byte[]>()))
				.Throw(new IOException());

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(atomicFileWriter);

			// One file system for all the services, as they share one disk in the app.
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		bool result = sut.Write("notes.txt", [4, 5, 6]);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Write" />: a hidden file of a text shows once its text is written.
	/// </summary>
	[Test]
	public void Write_Shows_A_Hidden_File()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		files
			.File
			.SetAttributes(NotesTextPath, FileAttributes.Hidden);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<AtomicFileWriter>()
				.As<IAtomicFileWriter>();
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		sut.Write("notes.txt", [4, 5, 6]);

		// Assert
		files.File.GetAttributes(NotesTextPath).HasFlag(FileAttributes.Hidden)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadTextFiles.Write" />: a read-only file of a text loses the attribute before the new bytes take its
	/// place, which Windows refuses for a read-only file, as the text is the user's to edit.
	/// </summary>
	[Test]
	public void Write_Takes_The_Read_Only_Attribute_Off_First()
	{
		// Arrange
		FileAttributes? attributes = null;

		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(NotepadFolder);

		files
			.File
			.WriteAllBytes(NotesTextPath, [1, 2, 3]);

		files
			.File
			.SetAttributes(NotesTextPath, FileAttributes.ReadOnly);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			IAtomicFileWriter atomicFileWriter = Substitute.For<IAtomicFileWriter>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(NotepadFolder);

			// The mock replaces a read-only file as any other, so the attributes are taken as the write begins.
			atomicFileWriter
				.When(x => x.WriteAllBytes(NotesTextPath, Arg.Any<byte[]>()))
				.Do(_ => attributes = files.File.GetAttributes(NotesTextPath));

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder.RegisterInstance(atomicFileWriter);
		});

		NotepadTextFiles sut = mock.Create<NotepadTextFiles>();

		// Act
		sut.Write("notes.txt", [4, 5, 6]);

		// Assert
		attributes!.Value.HasFlag(FileAttributes.ReadOnly)
			.Should()
			.BeFalse();
	}
	#endregion
}
