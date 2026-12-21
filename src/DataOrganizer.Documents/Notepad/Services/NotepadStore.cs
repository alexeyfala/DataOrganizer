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
using System.Linq;

namespace DataOrganizer.Documents.Notepad.Services;

/// <inheritdoc cref="INotepadStore" />
internal sealed class NotepadStore : INotepadStore
{
	#region Data
	/// <inheritdoc cref="IAtomicFileWriter" />
	private readonly IAtomicFileWriter _atomicFileWriter;

	/// <summary>
	/// Directory the files of the texts live in.
	/// </summary>
	private readonly string _directoryPath;

	/// <inheritdoc cref="IFileEraser" />
	private readonly IFileEraser _fileEraser;

	/// <inheritdoc cref="INotepadFileNames" />
	private readonly INotepadFileNames _fileNames;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <summary>
	/// File the settings of the tabs live in.
	/// </summary>
	private readonly string _settingsFilePath;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the folder of the notepad and the file of its settings from the environment of the instance.
	/// </summary>
	public NotepadStore(
		IAppEnvironment appEnvironment,
		IAtomicFileWriter atomicFileWriter,
		IFileEraser fileEraser,
		IFileSystem fileSystem,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		INotepadFileNames fileNames)
	{
		_directoryPath = appEnvironment.NotepadDirectoryPath;

		_settingsFilePath = appEnvironment.GetSettingsFilePath(nameof(NotepadViewSettings));

		_atomicFileWriter = atomicFileWriter;

		_fileEraser = fileEraser;

		_fileSystem = fileSystem;

		_jsonSerializer = jsonSerializer;

		_logger = logger;

		_fileNames = fileNames;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Erase(string fileName)
	{
		string filePath = GetFilePath(fileName);

		// The erasure would write through a link into the file it points to, so a link stays as it is.
		if (IsLink(fileName) || !_fileSystem.File.Exists(filePath))
		{
			return;
		}

		try
		{
			_fileEraser.EraseAndDeleteFile(filePath);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);
		}
	}

	/// <inheritdoc />
	public string[] FindFileNames()
	{
		if (!_fileSystem
			.Directory
			.Exists(_directoryPath))
		{
			return [];
		}

		try
		{
			// The listing takes hidden files too, so hiding a file does not hide its text.
			return [.. _fileSystem
				.Directory
				.EnumerateFiles(_directoryPath)
				.Select(x => Path.GetFileName(x))
				.Where(_fileNames.IsNotepadFile)];
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return [];
		}
	}

	/// <inheritdoc />
	public bool IsLink(string fileName)
	{
		try
		{
			return _fileSystem
				.FileInfo
				.New(GetFilePath(fileName))
				.LinkTarget is not null;
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return false;
		}
	}

	/// <inheritdoc />
	public byte[]? Read(string fileName)
	{
		string filePath = GetFilePath(fileName);

		try
		{
			return _fileSystem.File.Exists(filePath)
				? _fileSystem.File.ReadAllBytes(filePath)
				: [];
		}
		// Stryker disable once Block : without the block the method returns null as well, and only the log goes
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return null;
		}
	}

	/// <inheritdoc />
	public NotepadViewSettings? ReadSettings()
	{
		if (!_fileSystem
			.File
			.Exists(_settingsFilePath))
		{
			return null;
		}

		try
		{
			// Read as text, which drops a byte order mark that the parser of UTF-8 bytes refuses.
			return _jsonSerializer.Deserialize<NotepadViewSettings>(
				_fileSystem.File.ReadAllText(_settingsFilePath),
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
	public bool Rename(string fileName, string newFileName)
	{
		try
		{
			_fileSystem
				.File
				.Move(GetFilePath(fileName), GetFilePath(newFileName));

			return true;
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return false;
		}
	}

	/// <inheritdoc />
	public bool Write(string fileName, byte[] contents)
	{
		string filePath = GetFilePath(fileName);

		try
		{
			_fileSystem
				.Directory
				.CreateDirectory(_directoryPath);

			MakeWritable(filePath);

			// The new file takes the place of the old one with attributes of its own, so a hidden file shows from then on.
			_atomicFileWriter.WriteAllBytes(filePath, contents);

			return true;
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			return false;
		}
	}

	/// <inheritdoc />
	public void WriteSettings(NotepadViewSettings settings)
	{
		try
		{
			if (Path.GetDirectoryName(_settingsFilePath) is { } directoryPath)
			{
				_fileSystem
					.Directory
					.CreateDirectory(directoryPath);
			}

			_atomicFileWriter.WriteAllBytes(
				_settingsFilePath,
				_jsonSerializer.SerializeToUtf8Bytes(settings, JsonDefaults.Options));
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the path of the file of the text of a tab.
	/// </summary>
	private string GetFilePath(string fileName) => Path.Combine(_directoryPath, fileName);

	/// <summary>
	/// Takes the read-only attribute off a file, which refuses the file that would take its place; the text of a tab is
	/// always the user's to edit.
	/// </summary>
	private void MakeWritable(string filePath)
	{
		if (!_fileSystem
			.File
			.Exists(filePath))
		{
			return;
		}

		FileAttributes attributes = _fileSystem.File.GetAttributes(filePath);

		if (!attributes.HasFlag(FileAttributes.ReadOnly))
		{
			return;
		}

		_fileSystem
			.File
			.SetAttributes(filePath, attributes & ~FileAttributes.ReadOnly);
	}
	#endregion
}
