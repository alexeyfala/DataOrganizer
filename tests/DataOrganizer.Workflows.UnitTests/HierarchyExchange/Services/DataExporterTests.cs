using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Enums;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.TestSupport.Models;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using DataOrganizer.Workflows.HierarchyExchange.Services;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Testably.Abstractions.Testing;

namespace DataOrganizer.Workflows.UnitTests.HierarchyExchange.Services;

/// <summary>
/// Tests of <see cref="DataExporter" /> type.
/// </summary>
[TestFixture]
internal sealed class DataExporterTests
{
	#region Methods
	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: the file picker asks before a file is written over.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Asks_Before_Overwriting_A_File()
	{
		// Arrange
		FileSaveParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			// The picker is closed, so the export stops at the choice.
			picker
				.SaveFileAsync(Arg.Do<FileSaveParameters>(x => parameters = x))
				.Returns((string?)null);

			builder.RegisterInstance(picker);
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([]);

		// Assert
		parameters!.ShowOverwritePrompt
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: every folder and file of the database, with contents and editor
	/// state, is written to the chosen JSON file.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Exports_To_Json()
	{
		// Arrange
		string filePath = RandomValues.CreateFileName(10, KnownFileExtensions.Json);

		FolderEntity[] folders = [.. EntityFactory.CreateFolders(2)];

		FileEntity[] files = [.. EntityFactory.CreateFiles(2)];

		ExplorerItemBase[] entities = [.. folders, .. files];

		MockFileSystem fileSystem = new();

		IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetAllFoldersAsync()
				.Returns(folders);

			dbAccess
				.GetAllFilesAsync(OptionalFileProperties.Contents | OptionalFileProperties.EditorState, Arg.Any<CancellationToken>())
				.Returns(files);

			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			picker
				.SaveFileAsync(Arg.Any<FileSaveParameters>())
				.Returns(filePath);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder.RegisterInstance(picker);

			builder.RegisterInstance(serializer);

			builder
				.RegisterType<JsonExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([]);

		// Assert
		fileSystem.Statistics.FileStream.Methods
			.Should()
			.ContainSingle(x => x.Name == nameof(IFileStreamFactory.New) && x.Parameters[0].Is(filePath));

		await serializer.Received(1).SerializeAsync(
			Arg.Is<Stream>(x => ((FileSystemStream)x).Name == fileSystem.Path.GetFullPath(filePath)),
			Arg.Is<ExplorerItemBase[]>(x => x.SequenceEqual(entities)),
			JsonDefaults.Options);
	}

	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: the database is copied into the chosen SQLite file.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Exports_To_Sqlite()
	{
		// Arrange
		string filePath = RandomValues.CreateFileName(10, KnownFileExtensions.Sqlite);

		IDbBackupService dbBackupService = Substitute.For<IDbBackupService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			picker
				.SaveFileAsync(Arg.Any<FileSaveParameters>())
				.Returns(filePath);

			builder.RegisterInstance(picker);

			builder.RegisterInstance(dbBackupService);

			builder
				.RegisterType<SqliteExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([]);

		// Assert
		await dbBackupService
			.Received(1)
			.CopyToAsync(filePath);
	}

	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: every folder and file of the database, with contents and editor
	/// state, is written to the chosen XML file.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Exports_To_Xml()
	{
		// Arrange
		string filePath = RandomValues.CreateFileName(10, KnownFileExtensions.Xml);

		FolderEntity[] folders = [.. EntityFactory.CreateFolders(2)];

		FileEntity[] files = [.. EntityFactory.CreateFiles(2)];

		ExplorerItemBase[] entities = [.. folders, .. files];

		MockFileSystem fileSystem = new();

		IXmlSerializer serializer = Substitute.For<IXmlSerializer>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetAllFoldersAsync()
				.Returns(folders);

			dbAccess
				.GetAllFilesAsync(OptionalFileProperties.Contents | OptionalFileProperties.EditorState, Arg.Any<CancellationToken>())
				.Returns(files);

			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			picker
				.SaveFileAsync(Arg.Any<FileSaveParameters>())
				.Returns(filePath);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder.RegisterInstance(picker);

			builder.RegisterInstance(serializer);

			builder
				.RegisterType<XmlExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([]);

		// Assert
		fileSystem.Statistics.FileStream.Methods
			.Should()
			.ContainSingle(x => x.Name == nameof(IFileStreamFactory.New) && x.Parameters[0].Is(filePath));

		serializer
			.Received(1)
			.Serialize(Arg.Is<Stream>(x => ((FileSystemStream)x).Name == fileSystem.Path.GetFullPath(filePath)), Arg.Is<ExplorerItemBase[]>(x => x.SequenceEqual(entities)));
	}

	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: the file picker offers each format as a file type, in a fixed
	/// order, and suggests JSON.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Offers_The_File_Types_Of_The_Formats()
	{
		// Arrange
		FileSaveParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			// The picker is closed, so the export stops at the choice.
			picker
				.SaveFileAsync(Arg.Do<FileSaveParameters>(x => parameters = x))
				.Returns((string?)null);

			builder.RegisterInstance(picker);

			// The file picker lists the formats in the order they are registered.
			builder
				.RegisterType<JsonExchangeFormat>()
				.As<IExchangeFormat>();

			builder
				.RegisterType<XmlExchangeFormat>()
				.As<IExchangeFormat>();

			builder
				.RegisterType<SqliteExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([]);

		// Assert
		parameters!.FileTypes.Select(static x => x.Name)
			.Should()
			.Equal(
				"JSON File",
				"XML File",
				"SQLite Database File");

		parameters.FileTypes.Select(static x => string.Join(", ", x.Patterns))
			.Should()
			.Equal(
				"*.json",
				"*.xml",
				"*.sqlite");

		parameters.FileTypes.Select(static x => string.Join(", ", x.MimeTypes!))
			.Should()
			.Equal(
				"application/json",
				"application/xml",
				"application/x-sqlite3");

		parameters.DefaultExtension
			.Should()
			.Be("json");
	}

	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: the title of the file picker shows the counts of every object.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Shows_The_Counts_Of_Every_Object()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.Add(ItemDtoFactory.CreateFileDto());

		folder
			.Children
			.Add(ItemDtoFactory.CreateFileDto());

		FileSaveParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			// The picker is closed, so the export stops at the choice.
			picker
				.SaveFileAsync(Arg.Do<FileSaveParameters>(x => parameters = x))
				.Returns((string?)null);

			builder.RegisterInstance(picker);
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([folder]);

		// Assert
		parameters!.Title
			.Should()
			.EndWith(": 3");
	}

	/// <summary>
	/// <see cref="DataExporter.ExportDataAsync" />: a file of a type no format knows is not written.
	/// </summary>
	[Test]
	public async Task ExportDataAsync_Writes_Nothing_To_A_File_Of_Another_Type()
	{
		// Arrange
		IDbBackupService dbBackupService = Substitute.For<IDbBackupService>();

		MockFileSystem fileSystem = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			picker
				.SaveFileAsync(Arg.Any<FileSaveParameters>())
				.Returns(RandomValues.CreateFileName(10, KnownFileExtensions.Txt));

			builder.RegisterInstance(dbBackupService);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder.RegisterInstance(picker);

			builder
				.RegisterType<JsonExchangeFormat>()
				.As<IExchangeFormat>();

			builder
				.RegisterType<XmlExchangeFormat>()
				.As<IExchangeFormat>();

			builder
				.RegisterType<SqliteExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportDataAsync([]);

		// Assert
		fileSystem.Statistics.FileStream.Methods
			.Should()
			.NotContain(x => x.Name == nameof(IFileStreamFactory.New));

		await dbBackupService
			.DidNotReceive()
			.CopyToAsync(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DataExporter.ExportPartAsync" />: the identifiers go to the format of the chosen file, which writes
	/// their objects into it.
	/// </summary>
	[Test]
	public async Task ExportPartAsync_Hands_The_Ids_To_The_Format_Of_The_Chosen_File()
	{
		// Arrange
		string filePath = RandomValues.CreateFileName(10, KnownFileExtensions.Json);

		HashSet<Guid> ids = [Guid.NewGuid()];

		IPartialExportFormat format = Substitute.For<IPartialExportFormat>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			format
				.Extension
				.Returns(KnownFileExtensions.Json);

			picker
				.SaveFileAsync(Arg.Any<FileSaveParameters>())
				.Returns(filePath);

			builder.RegisterInstance<IExchangeFormat>(format);

			builder.RegisterInstance(picker);
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportPartAsync([], ids);

		// Assert
		await format
			.Received(1)
			.ExportPartAsync(filePath, ids);
	}

	/// <summary>
	/// <see cref="DataExporter.ExportPartAsync" />: the file picker offers only the formats that write a part of the
	/// objects, not the copy of the whole database.
	/// </summary>
	[Test]
	public async Task ExportPartAsync_Offers_Only_The_Formats_That_Write_A_Part()
	{
		// Arrange
		HashSet<Guid> ids = [Guid.NewGuid()];

		FileSaveParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			// The picker is closed, so the export stops at the choice.
			picker
				.SaveFileAsync(Arg.Do<FileSaveParameters>(x => parameters = x))
				.Returns((string?)null);

			builder.RegisterInstance(picker);

			builder
				.RegisterType<JsonExchangeFormat>()
				.As<IExchangeFormat>();

			builder
				.RegisterType<XmlExchangeFormat>()
				.As<IExchangeFormat>();

			builder
				.RegisterType<SqliteExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportPartAsync([], ids);

		// Assert
		parameters!.FileTypes.Select(static x => x.Name)
			.Should()
			.Equal("JSON File", "XML File");
	}

	/// <summary>
	/// <see cref="DataExporter.ExportPartAsync" />: the title of the file picker shows the counts of the objects of
	/// the identifiers only.
	/// </summary>
	[Test]
	public async Task ExportPartAsync_Shows_The_Counts_Of_The_Exported_Objects()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		folder
			.Children
			.Add(file);

		folder
			.Children
			.Add(ItemDtoFactory.CreateFileDto());

		HashSet<Guid> ids = [folder.Id, file.Id];

		FileSaveParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			// The picker is closed, so the export stops at the choice.
			picker
				.SaveFileAsync(Arg.Do<FileSaveParameters>(x => parameters = x))
				.Returns((string?)null);

			builder.RegisterInstance(picker);
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportPartAsync([folder], ids);

		// Assert
		parameters!.Title
			.Should()
			.EndWith(": 2");
	}

	/// <summary>
	/// <see cref="DataExporter.ExportPartAsync" />: a part is never written into a SQLite file, which is a copy of
	/// the whole database.
	/// </summary>
	[Test]
	public async Task ExportPartAsync_Writes_Nothing_To_A_Sqlite_File()
	{
		// Arrange
		HashSet<Guid> ids = [Guid.NewGuid()];

		IDbBackupService dbBackupService = Substitute.For<IDbBackupService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			picker
				.SaveFileAsync(Arg.Any<FileSaveParameters>())
				.Returns(RandomValues.CreateFileName(10, KnownFileExtensions.Sqlite));

			builder.RegisterInstance(dbBackupService);

			builder.RegisterInstance(picker);

			builder
				.RegisterType<SqliteExchangeFormat>()
				.As<IExchangeFormat>();
		});

		DataExporter sut = mock.Create<DataExporter>();

		// Act
		await sut.ExportPartAsync([], ids);

		// Assert
		await dbBackupService
			.DidNotReceive()
			.CopyToAsync(Arg.Any<string>());
	}
	#endregion
}
