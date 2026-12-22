using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System;
using System.IO;
using System.IO.Abstractions;

namespace DataOrganizer.Documents.Notepad.Services;

/// <inheritdoc cref="INotepadSettingsStore" />
internal sealed class NotepadSettingsStore : INotepadSettingsStore
{
	#region Data
	/// <inheritdoc cref="IAtomicFileWriter" />
	private readonly IAtomicFileWriter _atomicFileWriter;

	/// <summary>
	/// File the settings of the tabs live in.
	/// </summary>
	private readonly string _filePath;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the file of the settings from the environment of the instance.
	/// </summary>
	public NotepadSettingsStore(
		IAppEnvironment appEnvironment,
		IAtomicFileWriter atomicFileWriter,
		IFileSystem fileSystem,
		IJsonSerializer jsonSerializer,
		ILogger logger)
	{
		_filePath = appEnvironment.GetSettingsFilePath(nameof(NotepadViewSettings));

		_atomicFileWriter = atomicFileWriter;

		_fileSystem = fileSystem;

		_jsonSerializer = jsonSerializer;

		_logger = logger;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public NotepadViewSettings? Read()
	{
		if (!_fileSystem
			.File
			.Exists(_filePath))
		{
			return null;
		}

		try
		{
			// Read as text, which drops a byte order mark that the parser of UTF-8 bytes refuses.
			return _jsonSerializer.Deserialize<NotepadViewSettings>(
				_fileSystem.File.ReadAllText(_filePath),
				JsonDefaults.StrictReadOptions);
		}
		// Stryker disable once Block : without the block the method returns null as well, and only the log goes
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return null;
		}
	}

	/// <inheritdoc />
	public void Write(NotepadViewSettings settings)
	{
		try
		{
			if (Path.GetDirectoryName(_filePath) is { } directoryPath)
			{
				_fileSystem
					.Directory
					.CreateDirectory(directoryPath);
			}

			_atomicFileWriter.WriteAllBytes(
				_filePath,
				_jsonSerializer.SerializeToUtf8Bytes(settings, JsonDefaults.Options));
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);
		}
	}
	#endregion
}
