using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System;
using System.IO;
using System.IO.Abstractions;

namespace DataOrganizer.Infrastructure.Settings.Services;

/// <inheritdoc cref="IJsonFileStore" />
internal sealed class JsonFileStore : IJsonFileStore
{
	#region Data
	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="JsonFileStore" /> class.
	/// </summary>
	public JsonFileStore(
		IFileSystem fileSystem,
		IJsonSerializer jsonSerializer,
		ILogger logger)
	{
		_fileSystem = fileSystem;

		_jsonSerializer = jsonSerializer;

		_logger = logger;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public T? Read<T>(string filePath)
	{
		if (!_fileSystem
			.File
			.Exists(filePath))
		{
			return default;
		}

		try
		{
			return _jsonSerializer.Deserialize<T>(
				_fileSystem.File.ReadAllText(filePath),
				JsonDefaults.StrictReadOptions);
		}
		// Stryker disable once Block : without the block the method returns the default as well, and only the log goes
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return default;
		}
	}

	/// <inheritdoc />
	public void Write<T>(T value, string filePath)
	{
		// Windows refuses to overwrite a hidden file.
		if (_fileSystem
			.File
			.Exists(filePath))
		{
			_fileSystem.SetFileHidden(filePath, false);
		}

		if (Path.GetDirectoryName(filePath) is { } parentDirectory)
		{
			_fileSystem
				.Directory
				.CreateDirectory(parentDirectory);
		}

		_fileSystem
			.File
			.WriteAllText(filePath, _jsonSerializer.Serialize(value, JsonDefaults.Options));
	}
	#endregion
}
