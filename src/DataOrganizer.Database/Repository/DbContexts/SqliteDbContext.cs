using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Diagnostics.CodeAnalysis;

namespace DataOrganizer.Database.Repository.DbContexts;

/// <summary>
/// A <see cref="DbContext" /> for Sqlite provider.
/// </summary>
public class SqliteDbContext : DbContext
{
	#region Data
	/// <summary>
	/// Name of the assembly that holds the EF Core migrations for this context.
	/// </summary>
	public const string MigrationsAssemblyName = "DataOrganizer.Database.Migrations";
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="SqliteDbContext" /> class.
	/// </summary>
	public SqliteDbContext(DbContextOptions<SqliteDbContext> options) : base(options)
	{
		// When used in DI, a constructor with these arguments is required.
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="SqliteDbContext" /> class.
	/// </summary>
	public SqliteDbContext()
	{
		// To be able to create migrations.
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	[ExcludeFromCodeCoverage(Justification = "Runs only under the EF Core tools at design time")]
	protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
	{
		if (EF.IsDesignTime && !optionsBuilder.IsConfigured)
		{
			optionsBuilder.UseSqlite(x => x.MigrationsAssembly(MigrationsAssemblyName));
		}

		base.OnConfiguring(optionsBuilder);
	}

	/// <inheritdoc />
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		// SQLite keeps no time zone with a date, and the dates of the entities are in UTC.
		ValueConverter<DateTime, DateTime> secondPrecisionConverter = new(
			x => new DateTime(x.Ticks - (x.Ticks % TimeSpan.TicksPerSecond), x.Kind),
			x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

		#region Base
		// With the TPC strategy SQLite cannot generate integer keys (it has no sequences or identity),
		// so the keys are GUIDs, which work on any database.
		modelBuilder
			.Entity<ExplorerItemBase>()
			.UseTpcMappingStrategy();

		modelBuilder
			.Entity<ExplorerItemBase>()
			.HasIndex(x => x.Id);

		modelBuilder
			.Entity<ExplorerItemBase>()
			.Property(x => x.CreatedAt)
			.HasConversion(secondPrecisionConverter);

		modelBuilder
			.Entity<ExplorerItemBase>()
			.Property(x => x.UpdatedAt)
			.HasConversion(secondPrecisionConverter);
		#endregion

		#region Folder
		// Stryker disable once Statement : the conventions of EF Core index the foreign key all the same
		modelBuilder
			.Entity<FolderEntity>()
			.HasIndex(x => x.ParentId);

		// Stryker disable once Statement : the conventions of EF Core find the same relationship
		modelBuilder
			.Entity<FolderEntity>()
			.HasMany(x => x.Children)
			.WithOne(x => x.Parent)
			.HasForeignKey(x => x.ParentId);

		modelBuilder
			.Entity<FolderEntity>()
			.ToTable("Folders");
		#endregion

		#region File
		// Stryker disable once Statement : the conventions of EF Core index the foreign key all the same
		modelBuilder
			.Entity<FileEntity>()
			.HasIndex(x => x.ParentId);

		// Stryker disable once Statement : the conventions of EF Core find the same relationship
		modelBuilder
			.Entity<FileEntity>()
			.HasMany(x => x.Hotkeys)
			.WithOne(x => x.Owner)
			.HasForeignKey(x => x.OwnerId);

		modelBuilder
			.Entity<FileEntity>()
			.ToTable("Files");
		#endregion

		#region Hotkey
		// Stryker disable once Statement : the conventions of EF Core index the foreign key all the same
		modelBuilder
			.Entity<HotkeyEntity>()
			.HasIndex(x => x.OwnerId);

		modelBuilder
			.Entity<HotkeyEntity>()
			.Property(x => x.Code)
			.HasConversion(new KeyCodeNameConverter());

		modelBuilder
			.Entity<HotkeyEntity>()
			.Property(x => x.Mask)
			.HasConversion(new EventMaskNameConverter());

		modelBuilder
			.Entity<HotkeyEntity>()
			.ToTable("Hotkeys");

		// Stryker disable once Statement : the properties of a hotkey are plain, so field and property agree
		modelBuilder
			.Entity<HotkeyEntity>()
			.UsePropertyAccessMode(PropertyAccessMode.Property);
		#endregion

		// Stryker disable once Statement : the base method does nothing
		base.OnModelCreating(modelBuilder);
	}
	#endregion
}
