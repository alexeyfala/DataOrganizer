using DataOrganizer.Database.Repository.Interceptors;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Services.Database;

/// <inheritdoc cref="IDbMaintenance" />
public sealed class DbMaintenance : IDbMaintenance
{
	#region Data
	/// <summary>
	/// Written to <c>PRAGMA user_version</c> once the free pages have been erased; it travels with the file.
	/// </summary>
	private const long SecureDeleteVersion = 1L;

	/// <inheritdoc cref="IDbContextService" />
	private readonly IDbContextService _dbContextService;

	/// <inheritdoc cref="IFileEraser" />
	private readonly IFileEraser _fileEraser;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DbMaintenance" /> class.
	/// </summary>
	public DbMaintenance(
		IDbContextService dbContextService,
		IFileEraser fileEraser,
		IFileSystem fileSystem,
		ILogger logger)
	{
		_dbContextService = dbContextService;

		_fileEraser = fileEraser;

		_fileSystem = fileSystem;

		_logger = logger;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task EraseFreePagesOnceAsync(CancellationToken token = default)
	{
		DbConnection connection = _dbContextService.GetDbConnection();

		bool wasClosed = connection.State != ConnectionState.Open;

		if (wasClosed)
		{
			await connection
				.OpenAsync(token)
				.ConfigureAwait(false);

			// The interceptor sees only the connections the context opens itself.
			// Stryker disable once Statement : the pragmas keep data off the disk while open, which a test cannot watch
			await SqlitePragmas
				.ApplyAsync(connection, token)
				.ConfigureAwait(false);
		}

		try
		{
			if (await ReadNumberAsync(
				connection,
				"PRAGMA user_version;",
				token).ConfigureAwait(false) >= SecureDeleteVersion)
			{
				return;
			}

			long freePages = await ReadNumberAsync(
				connection,
				"PRAGMA freelist_count;",
				token).ConfigureAwait(false);

			if (freePages > 0L)
			{
				_logger.LogInformation($"Rewriting the database to erase {freePages} free pages.");

				await ExecuteAsync(
					connection,
					"VACUUM;",
					token).ConfigureAwait(false);
			}

			await ExecuteAsync(
				connection,
				string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version = {SecureDeleteVersion};"),
				token).ConfigureAwait(false);
		}
		finally
		{
			if (wasClosed)
			{
				await connection
					.CloseAsync()
					.ConfigureAwait(false);
			}
		}
	}

	/// <inheritdoc />
	public void ErasePendingBackups()
	{
		string directoryPath = DatabaseBackup.GetDirectoryPath(_dbContextService.GetDbFilePath());

		if (!_fileSystem
			.Directory
			.Exists(directoryPath))
		{
			return;
		}

		foreach (string filePath in _fileSystem.Directory.EnumerateFiles(directoryPath))
		{
			try
			{
				_fileEraser.EraseAndDeleteFile(filePath);

				_logger.LogInformation($@"Erased a leftover copy of the database ""{filePath}""");
			}
			catch (Exception ex)
			{
				_logger.LogException(ex);
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Executes a statement that returns nothing.
	/// </summary>
	private static async Task ExecuteAsync(
		DbConnection connection,
		string sql,
		CancellationToken token)
	{
		DbCommand command = connection.CreateCommand();

		await using (command.ConfigureAwait(false))
		{
			command.CommandText = sql;

			await command
				.ExecuteNonQueryAsync(token)
				.ConfigureAwait(false);
		}
	}

	/// <summary>
	/// Reads the single number a pragma reports.
	/// </summary>
	private static async Task<long> ReadNumberAsync(
		DbConnection connection,
		string sql,
		CancellationToken token)
	{
		DbCommand command = connection.CreateCommand();

		await using (command.ConfigureAwait(false))
		{
			command.CommandText = sql;

			object? value = await command
				.ExecuteScalarAsync(token)
				.ConfigureAwait(false);

			return value is long number ? number : 0L;
		}
	}
	#endregion
}
