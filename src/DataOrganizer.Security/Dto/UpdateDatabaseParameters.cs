using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;

namespace DataOrganizer.Security.Dto;

/// <summary>
/// The processed contents and notes of a folder and its files, with the wrapped key and the new encryption status.
/// </summary>
internal sealed record UpdateDatabaseParameters
{
	#region Properties
	/// <summary>
	/// The sequence of contents.
	/// </summary>
	public required ValidatedContents[] Contents { get; init; }

	/// <inheritdoc cref="FolderDto.EncryptedDek" />
	public required byte[]? EncryptedDek { get; init; }

	/// <summary>
	/// A sequence to <see cref="FileDto" /> objects.
	/// </summary>
	public required FileDto[] Files { get; init; }

	/// <inheritdoc cref="FolderDto" />
	public required FolderDto Folder { get; init; }

	/// <summary>
	/// The new encryption status.
	/// </summary>
	public required EncryptionStatus NewStatus { get; init; }

	/// <summary>
	/// The processed notes of the folder and of its objects.
	/// </summary>
	public required NoteUpdate[] Notes { get; init; }
	#endregion
}
