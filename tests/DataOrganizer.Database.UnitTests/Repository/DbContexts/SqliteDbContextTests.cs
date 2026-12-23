using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.DbContexts;
using DataOrganizer.TestSupport.Database;
using DataOrganizer.TestSupport.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharpHook.Data;
using System;
using System.Data.Common;
using System.Threading.Tasks;

namespace DataOrganizer.Database.UnitTests.Repository.DbContexts;

/// <summary>
/// Tests of <see cref="SqliteDbContext" /> type.
/// </summary>
[TestFixture]
internal sealed class SqliteDbContextTests
{
	#region Methods
	/// <summary>
	/// <see cref="SqliteDbContext" />: loads the files when a hotkey holds a key the library no longer has.
	/// </summary>
	[Test]
	public async Task File_With_Unknown_Key_Name_Is_Loaded()
	{
		// Arrange
		using TestDatabase database = new();

		await AddFileWithHotkeyAsync(database, KeyCode.VcA, EventMask.LeftCtrl);

		await ExecuteAsync(database, "UPDATE Hotkeys SET Code = 'VcKanji'");

		database
			.Context
			.ChangeTracker
			.Clear();

		// Act
		FileEntity[] result = await LoadFilesAsync(database);

		// Assert
		HotkeyEntity hotkey = result
			.Should()
			.ContainSingle()
			.Which
			.Hotkeys
			.Should()
			.ContainSingle()
			.Which;

		hotkey
			.Code
			.Should()
			.Be(KeyCode.VcUndefined);

		hotkey
			.Mask
			.Should()
			.Be(EventMask.LeftCtrl);
	}

	/// <summary>
	/// <see cref="SqliteDbContext" />: loads the files when a hotkey holds a mask the library no longer has.
	/// </summary>
	[Test]
	public async Task File_With_Unknown_Mask_Name_Is_Loaded()
	{
		// Arrange
		using TestDatabase database = new();

		await AddFileWithHotkeyAsync(database, KeyCode.VcA, EventMask.LeftCtrl);

		await ExecuteAsync(database, "UPDATE Hotkeys SET Mask = 'LeftHyper'");

		database
			.Context
			.ChangeTracker
			.Clear();

		// Act
		FileEntity[] result = await LoadFilesAsync(database);

		// Assert
		HotkeyEntity hotkey = result
			.Should()
			.ContainSingle()
			.Which
			.Hotkeys
			.Should()
			.ContainSingle()
			.Which;

		hotkey
			.Code
			.Should()
			.Be(KeyCode.VcA);

		hotkey
			.Mask
			.Should()
			.Be(EventMask.None);
	}

	/// <summary>
	/// <see cref="SqliteDbContext" />: keeps a hotkey as the names of its key and its mask.
	/// </summary>
	[Test]
	public async Task Hotkey_Is_Stored_By_Name()
	{
		// Arrange
		using TestDatabase database = new();

		await AddFileWithHotkeyAsync(database, KeyCode.VcA, EventMask.LeftCtrl);

		// Act
		object? code = await ExecuteScalarAsync(database, "SELECT Code FROM Hotkeys");

		object? mask = await ExecuteScalarAsync(database, "SELECT Mask FROM Hotkeys");

		// Assert
		code
			.Should()
			.Be("VcA");

		mask
			.Should()
			.Be("LeftCtrl");
	}

	/// <summary>
	/// <see cref="SqliteDbContext.OnModelCreating" />: the dates of the objects are stored cut to whole seconds.
	/// </summary>
	[TestCase(nameof(ExplorerItemBase.CreatedAt))]
	[TestCase(nameof(ExplorerItemBase.UpdatedAt))]
	public void OnModelCreating_Cuts_The_Dates_To_Whole_Seconds(string propertyName)
	{
		// Arrange
		DbContextOptions<SqliteDbContext> options = new DbContextOptionsBuilder<SqliteDbContext>()
			.UseSqlite("DataSource=:memory:")
			// The model is built for this test rather than taken from the cache of the process.
			.EnableServiceProviderCaching(false)
			.Options;

		using SqliteDbContext sut = new(options);

		// Act
		ValueConverter converter = sut
			.Model
			.FindEntityType(typeof(FolderEntity))!
			.FindProperty(propertyName)!
			.GetValueConverter()!;

		// Assert
		converter.ConvertToProvider(new DateTime(2026, 10, 30, 1, 2, 3, 456, DateTimeKind.Utc))
			.Should()
			.Be(new DateTime(2026, 10, 30, 1, 2, 3, DateTimeKind.Utc));
	}

	/// <summary>
	/// <see cref="SqliteDbContext.OnModelCreating" />: the model holds no change that the latest migration lacks, so every
	/// change of the schema ships with its migration.
	/// </summary>
	[Test]
	public void OnModelCreating_Matches_The_Latest_Migration()
	{
		// Arrange
		DbContextOptions<SqliteDbContext> options = new DbContextOptionsBuilder<SqliteDbContext>()
			.UseSqlite("DataSource=:memory:", static x => x.MigrationsAssembly(SqliteDbContext.MigrationsAssemblyName))
			// The model is built for this test rather than taken from the cache of the process.
			.EnableServiceProviderCaching(false)
			.Options;

		using SqliteDbContext sut = new(options);

		// Act
		bool hasChanges = sut
			.Database
			.HasPendingModelChanges();

		// Assert
		hasChanges
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SqliteDbContext.OnModelCreating" />: the dates of an object come back from the database as the same
	/// moments in UTC.
	/// </summary>
	[Test]
	public async Task OnModelCreating_Reads_The_Dates_In_Utc()
	{
		// Arrange
		using TestDatabase database = new();

		FileEntity file = EntityFactory.CreateFile();

		file.CreatedAt = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

		file.UpdatedAt = new DateTime(2026, 12, 10, 13, 0, 0, DateTimeKind.Utc);

		database
			.Context
			.Add(file);

		await database
			.Context
			.SaveChangesAsync();

		database
			.Context
			.ChangeTracker
			.Clear();

		// Act
		FileEntity[] result = await LoadFilesAsync(database);

		// Assert
		FileEntity loaded = result
			.Should()
			.ContainSingle()
			.Which;

		loaded.CreatedAt
			.Should()
			.Be(new DateTime(2026, 12, 10, 12, 0, 0))
			.And
			.BeIn(DateTimeKind.Utc);

		loaded.UpdatedAt
			.Should()
			.Be(new DateTime(2026, 12, 10, 13, 0, 0))
			.And
			.BeIn(DateTimeKind.Utc);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Adds a file that owns a single hotkey.
	/// </summary>
	private static async Task AddFileWithHotkeyAsync(
		TestDatabase database,
		KeyCode code,
		EventMask mask)
	{
		Guid ownerId = Guid.NewGuid();

		FileEntity file = new()
		{
			Id = ownerId,
			Index = 0,
			Name = "file",
			Kind = EntityKind.File,
			Contents = []
		};

		file
			.Hotkeys
			.Add(new()
			{
				Code = code,
				Id = Guid.NewGuid(),
				Index = 0,
				Mask = mask,
				OwnerId = ownerId
			});

		database
			.Context
			.Add(file);

		await database
			.Context
			.SaveChangesAsync();
	}

	/// <summary>
	/// Creates a command on the connection the context uses.
	/// </summary>
	private static DbCommand CreateCommand(TestDatabase database, string sql)
	{
		DbCommand command = database
			.Context
			.Database
			.GetDbConnection()
			.CreateCommand();

		command.CommandText = sql;

		return command;
	}

	/// <summary>
	/// Runs a statement against the database behind the context.
	/// </summary>
	private static async Task ExecuteAsync(TestDatabase database, string sql)
	{
		await using DbCommand command = CreateCommand(database, sql);

		await command.ExecuteNonQueryAsync();
	}

	/// <summary>
	/// Reads the first column of the first row a query returns.
	/// </summary>
	private static async Task<object?> ExecuteScalarAsync(TestDatabase database, string sql)
	{
		await using DbCommand command = CreateCommand(database, sql);

		return await command.ExecuteScalarAsync();
	}

	/// <summary>
	/// Loads the files together with their hotkeys.
	/// </summary>
	private static Task<FileEntity[]> LoadFilesAsync(TestDatabase database)
	{
		return database
			.Context
			.Set<FileEntity>()
			.Include(x => x.Hotkeys)
			.ToArrayAsync();
	}
	#endregion
}
