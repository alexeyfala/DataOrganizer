using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.TestSupport.Common;
using NSubstitute;
using System;
using System.IO;
using System.IO.Abstractions;
using System.Text;
using Testably.Abstractions.Testing;

namespace DataOrganizer.Documents.UnitTests.Notepad.Services;

/// <summary>
/// Tests of <see cref="NotepadSettingsStore" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadSettingsStoreTests
{
	#region Data
	/// <summary>
	/// Name of the directory the settings live in.
	/// </summary>
	private const string SettingsFolderName = "settings";

	/// <summary>
	/// Directory the settings live in.
	/// </summary>
	private static readonly string SettingsFolder = TestPath.Combine(SettingsFolderName);

	/// <summary>
	/// Path of the file the settings of the tabs live in.
	/// </summary>
	private static readonly string SettingsPath = TestPath.Combine(SettingsFolderName, $"{nameof(NotepadViewSettings)}.json");
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="NotepadSettingsStore.Read" />: a file of the settings that is not there is not read.
	/// </summary>
	[Test]
	public void Read_Does_Not_Read_A_Missing_File()
	{
		// Arrange
		MockFileSystem files = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		sut.Read();

		// Assert
		files.Statistics.File.Methods
			.Should()
			.NotContain(x => x.Name == nameof(IFile.ReadAllText));
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Read" />: settings that an editor saved with a byte order mark are read.
	/// </summary>
	[Test]
	public void Read_Reads_Settings_With_A_Byte_Order_Mark()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(SettingsFolder);

		files
			.File
			.WriteAllBytes(
				SettingsPath,
				[
					.. Encoding.UTF8.GetPreamble(),
					.. Encoding.UTF8.GetBytes("""{ "SelectedTabFileName": "notes.txt", "Tabs": [] }""")
				]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		NotepadViewSettings? result = sut.Read();

		// Assert
		result!.SelectedTabFileName
			.Should()
			.Be("notes.txt");
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Read" />: settings with a tab whose file name is <c>null</c> are not read, so they
	/// give none.
	/// </summary>
	[Test]
	public void Read_Returns_Nothing_For_A_Tab_Without_A_File_Name()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(SettingsFolder);

		files
			.File
			.WriteAllText(
				SettingsPath,
				"""{ "SelectedTabFileName": null, "Tabs": [{ "EditorState": null, "FileName": null, "Split": null }] }""");

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		NotepadViewSettings? result = sut.Read();

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Read" />: settings that cannot be read, such as a file cut short, give none.
	/// </summary>
	[Test]
	public void Read_Returns_Nothing_When_The_Settings_Cannot_Be_Read()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(SettingsFolder);

		files
			.File
			.WriteAllBytes(SettingsPath, Encoding.UTF8.GetBytes("""{ "SelectedTabFileName": "notes.txt", "Tabs": ["""));

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		NotepadViewSettings? result = sut.Read();

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Read" />: before the first write there are no settings.
	/// </summary>
	[Test]
	public void Read_Returns_Nothing_Without_A_File()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			// One file system for all the services, as they share one disk in the app.
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		NotepadViewSettings? result = sut.Read();

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Read" />: the settings come back as they were written, with the state of the editor
	/// of each tab and its split.
	/// </summary>
	[Test]
	public void Read_Returns_The_Written_Settings()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "plan.txt",
			Tabs =
			[
				new()
				{
					EditorState = new FileEditorState
					{
						Bookmarks = [3, 5],
						CaretPosition = new()
						{
							Column = 4,
							Line = 2,
							VisualColumn = -1
						},
						Encoding = Encoding.Unicode.WebName,
						FoldedBlocks = [10],
						FontSize = 16.0,
						ScrollOffset = new(0, 120),
						SelectionLength = 3,
						SelectionStart = 7,
						ShowEndOfLine = true,
						ShowSpaces = true,
						ShowTabs = true,
						SyntaxLanguage = "csharp",
						WordWrap = true
					},
					FileName = "notes.txt",
					Split = 0.3
				},
				new()
				{
					EditorState = null,
					FileName = "plan.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			// One file system for all the services, as they share one disk in the app.
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();

			builder
				.RegisterType<AtomicFileWriter>()
				.As<IAtomicFileWriter>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		sut.Write(settings);

		// Act
		NotepadViewSettings? result = sut.Read();

		// Assert
		result
			.Should()
			.BeEquivalentTo(
				settings,
				options => options
					.ComparingByMembers<FileEditorState>()
					.WithStrictOrdering());
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Write" />: a write that fails does not throw.
	/// </summary>
	[Test]
	public void Write_Does_Not_Throw_When_The_Settings_Cannot_Be_Written()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "notes.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "notes.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			IAtomicFileWriter atomicFileWriter = Substitute.For<IAtomicFileWriter>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			atomicFileWriter
				.When(x => x.WriteAllBytes(SettingsPath, Arg.Any<byte[]>()))
				.Throw(new IOException());

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(atomicFileWriter);

			// One file system for all the services, as they share one disk in the app.
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		Action act = () => sut.Write(settings);

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="NotepadSettingsStore.Write" />: the settings take the place of their file at once, so a write cut short
	/// leaves the old ones.
	/// </summary>
	[Test]
	public void Write_Puts_The_Settings_In_Place_Atomically()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "notes.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "notes.txt",
					Split = null
				}
			]
		};

		MockFileSystem files = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.GetSettingsFilePath(nameof(NotepadViewSettings))
				.Returns(SettingsPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<AtomicFileWriter>()
				.As<IAtomicFileWriter>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		NotepadSettingsStore sut = mock.Create<NotepadSettingsStore>();

		// Act
		sut.Write(settings);

		// Assert
		files.Statistics.File.Methods
			.Should()
			.ContainSingle(x => x.Name == nameof(IFile.Move) && x.Parameters[1].Is(SettingsPath));
	}
	#endregion
}
