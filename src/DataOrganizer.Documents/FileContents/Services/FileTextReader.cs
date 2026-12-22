using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.FileContents.Services;

/// <inheritdoc cref="IFileTextReader" />
internal sealed class FileTextReader : IFileTextReader, IUnlockedFileTextReader
{
	#region Data
	/// <inheritdoc cref="IEditorStateStore" />
	private readonly IEditorStateStore _editorStateStore;

	/// <inheritdoc cref="IFileContentsReader" />
	private readonly IFileContentsReader _fileContentsReader;

	/// <inheritdoc cref="IJsonSerializer" />
	private readonly IJsonSerializer _jsonSerializer;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="FileTextReader" /> class.
	/// </summary>
	public FileTextReader(
		IEditorStateStore editorStateStore,
		IFileContentsReader fileContentsReader,
		IJsonSerializer jsonSerializer)
	{
		_editorStateStore = editorStateStore;

		_fileContentsReader = fileContentsReader;

		_jsonSerializer = jsonSerializer;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<FileTextReading> ReadAsync(FileDto file, string header)
	{
		FileContentsReading reading = await _fileContentsReader
			.ReadAsync(file, header)
			.ConfigureAwait(false);

		return await DecodeAsync(file, reading).ConfigureAwait(false);
	}

	/// <inheritdoc />
	public async Task<FileTextReading> ReadUnlockedAsync(FileDto file)
	{
		FileContentsReading reading = await _fileContentsReader
			.ReadUnlockedAsync(file)
			.ConfigureAwait(false);

		return await DecodeAsync(file, reading).ConfigureAwait(false);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the text of the contents of a file once they are opened, then wipes them if they were decrypted.
	/// </summary>
	private async Task<FileTextReading> DecodeAsync(FileDto file, FileContentsReading reading)
	{
		if (reading.Status == FileContentsStatus.Damaged)
		{
			return new()
			{
				Status = FileTextStatus.Damaged
			};
		}

		if (reading.Status == FileContentsStatus.Closed)
		{
			return new()
			{
				Status = FileTextStatus.Closed
			};
		}

		byte[] contents = reading.Contents;

		try
		{
			string? encoding = await FindChosenEncodingAsync(file).ConfigureAwait(false);

			if (FileTextCodec.TryRead(contents, encoding) is not { Text: var text })
			{
				return new()
				{
					Status = FileTextStatus.NotText
				};
			}

			return new()
			{
				Status = text.Length == 0
					? FileTextStatus.Empty
					: FileTextStatus.Text,
				Text = text
			};
		}
		finally
		{
			if (file.EncryptionStatus != EncryptionStatus.None)
			{
				contents.ZeroMemory();
			}
		}
	}

	/// <summary>
	/// Returns the web name of the encoding chosen for the text of a file, from its state or, for a file not opened yet,
	/// from the stored one; <c>null</c> when the text takes the encoding found from the contents.
	/// </summary>
	private async Task<string?> FindChosenEncodingAsync(FileDto file)
	{
		// The tree carries no editor states, so a file not opened in the session has its own read on demand.
		string? json = file.EditorState ?? await _editorStateStore
			.ReadAsync(file.Id)
			.ConfigureAwait(false);

		if (json is null)
		{
			return null;
		}

		try
		{
			return _jsonSerializer
				.Deserialize<FileEditorState>(json, JsonDefaults.StrictReadOptions)
				.Encoding;
		}
		// Stryker disable once Block : without the block the method returns null as well
		catch (JsonException)
		{
			// A state that cannot be read holds no choice, and the editor writes a new one once the file opens.
			return null;
		}
	}
	#endregion
}
