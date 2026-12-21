using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Hierarchy.Dto;
using System;

namespace DataOrganizer.Security.Dto;

/// <summary>
/// The processed note of an explorer object.
/// </summary>
internal sealed record NoteUpdate
{
	#region Properties
	/// <summary>
	/// Identifier of the object.
	/// </summary>
	public required Guid Id { get; init; }

	/// <summary>
	/// Kind of the object.
	/// </summary>
	public required EntityKind Kind { get; init; }

	/// <summary>
	/// The note in its new form.
	/// </summary>
	public required byte[] Note { get; init; }
	#endregion

	#region Methods
	/// <summary>
	/// <c>True</c> when the note belongs to a <see cref="FolderDto" />.
	/// </summary>
	public bool IsFolderNote() => Kind == EntityKind.Folder;
	#endregion
}
