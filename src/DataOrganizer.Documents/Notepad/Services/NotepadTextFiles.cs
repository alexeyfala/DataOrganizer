using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System;
using System.IO;
using System.IO.Abstractions;
using System.Linq;

namespace DataOrganizer.Documents.Notepad.Services;

/// <inheritdoc cref="INotepadTextFiles" />
internal sealed class NotepadTextFiles : INotepadFileList, INotepadTextFiles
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

	/// <inheritdoc cref="INotepadFileFilter" />
	private readonly INotepadFileFilter _fileFilter;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the folder of the notepad from the environment of the instance.
	/// </summary>
	public NotepadTextFiles(
		IAppEnvironment appEnvironment,
		IAtomicFileWriter atomicFileWriter,
		IFileEraser fileEraser,
		IFileSystem fileSystem,
		ILogger logger,
		INotepadFileFilter fileFilter)
	{
		_directoryPath = appEnvironment.NotepadDirectoryPath;

		_atomicFileWriter = atomicFileWriter;

		_fileEraser = fileEraser;

		_fileSystem = fileSystem;

		_logger = logger;

		_fileFilter = fileFilter;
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
				.Where(_fileFilter.IsNotepadFile)];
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
