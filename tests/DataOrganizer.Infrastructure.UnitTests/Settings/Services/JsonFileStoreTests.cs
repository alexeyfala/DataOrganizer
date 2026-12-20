using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Infrastructure.WindowContracts.Enums;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.TestSupport.Common;
using NSubstitute;
using Serilog;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using Testably.Abstractions.Testing;

namespace DataOrganizer.Infrastructure.UnitTests.Settings.Services;

/// <summary>
/// Tests of <see cref="JsonFileStore" /> type.
/// </summary>
[TestFixture]
internal sealed class JsonFileStoreTests
{
	#region Data
	/// <summary>
	/// Name of the folder the settings live in.
	/// </summary>
	private const string FolderName = "settings";

	/// <summary>
	/// Path of the file the value is kept in.
	/// </summary>
	private static readonly string FilePath = TestPath.Combine(FolderName, "sample.json");

	/// <summary>
	/// Folder the value is kept in.
	/// </summary>
	private static readonly string Folder = TestPath.Combine(FolderName);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="JsonFileStore.Read{T}" />: a file that cannot be parsed gives the default value.
	/// </summary>
	[Test]
	public void Read_Gives_The_Default_For_A_Malformed_File()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(Folder);

		files
			.File
			.WriteAllText(FilePath, """{ "Name": """);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		JsonSample? result = sut.Read<JsonSample>(FilePath);

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="JsonFileStore.Read{T}" />: a missing file gives the default value and leaves the log alone.
	/// </summary>
	[Test]
	public void Read_Gives_The_Default_For_A_Missing_File_Silently()
	{
		// Arrange
		ILogger logger = Substitute.For<ILogger>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(logger);

			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		JsonSample? result = sut.Read<JsonSample>(FilePath);

		// Assert
		result
			.Should()
			.BeNull();

		logger
			.ReceivedCalls()
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="JsonFileStore.Read{T}" />: a <c>null</c> in a non-nullable property gives the default value.
	/// </summary>
	[Test]
	public void Read_Gives_The_Default_For_A_Null_In_A_Non_Nullable_Property()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(Folder);

		files
			.File
			.WriteAllText(FilePath, """{ "Name": null, "Number": 42 }""");

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		JsonSample? result = sut.Read<JsonSample>(FilePath);

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="JsonFileStore.Read{T}" />: a number that names no member of an enum gives the default value.
	/// </summary>
	[Test]
	public void Read_Gives_The_Default_For_A_Number_Outside_An_Enum()
	{
		// Arrange
		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(Folder);

		files
			.File
			.WriteAllText(FilePath, "5");

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		WindowKind result = sut.Read<WindowKind>(FilePath);

		// Assert
		result
			.Should()
			.Be(default);
	}

	/// <summary>
	/// <see cref="JsonFileStore.Read{T}" />: a file that is there but cannot be read reaches the log.
	/// </summary>
	[Test]
	public void Read_Logs_A_File_That_Cannot_Be_Read()
	{
		// Arrange
		ILogger logger = Substitute.For<ILogger>();

		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(Folder);

		files
			.File
			.WriteAllText(FilePath, """{ "Name": """);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(logger);

			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		_ = sut.Read<JsonSample>(FilePath);

		// Assert
		logger.ReceivedCalls().SelectMany(static x => x.GetArguments()).OfType<JsonException>()
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="JsonFileStore.Write{T}" />, <see cref="JsonFileStore.Read{T}" />: the value read back is the one written,
	/// and the folder of the file is created for it.
	/// </summary>
	[Test]
	public void Write_Keeps_The_Value_For_The_Read()
	{
		// Arrange
		JsonSample sample = new()
		{
			Name = "name",
			Number = 42
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<MockFileSystem>()
				.As<IFileSystem>()
				.SingleInstance();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		sut.Write(sample, FilePath);

		// Assert
		sut.Read<JsonSample>(FilePath)
			.Should()
			.BeEquivalentTo(sample);
	}

	/// <summary>
	/// <see cref="JsonFileStore.Write{T}" />: a hidden file is overwritten and stays visible.
	/// </summary>
	[Test]
	public void Write_Overwrites_A_Hidden_File()
	{
		// Arrange
		JsonSample sample = new()
		{
			Name = "name",
			Number = 42
		};

		MockFileSystem files = new();

		files
			.Directory
			.CreateDirectory(Folder);

		files
			.File
			.WriteAllText(FilePath, "{}");

		files
			.File
			.SetAttributes(FilePath, FileAttributes.Hidden);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IFileSystem>(files);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		JsonFileStore sut = mock.Create<JsonFileStore>();

		// Act
		sut.Write(sample, FilePath);

		// Assert
		sut.Read<JsonSample>(FilePath)
			.Should()
			.BeEquivalentTo(sample);

		files.File.GetAttributes(FilePath).HasFlag(FileAttributes.Hidden)
			.Should()
			.BeFalse();
	}
	#endregion
}

/// <summary>
/// Sample value kept in a Json file.
/// </summary>
internal sealed class JsonSample
{
	/// <summary>
	/// Name kept in the sample.
	/// </summary>
	public string Name { get; init; } = string.Empty;

	/// <summary>
	/// Number kept in the sample.
	/// </summary>
	public int Number { get; init; }
}
