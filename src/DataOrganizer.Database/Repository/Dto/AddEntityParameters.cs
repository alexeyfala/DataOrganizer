using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using System;

namespace DataOrganizer.Database.Repository.Dto;

/// <summary>
/// The values a new file or folder is created with.
/// </summary>
public readonly struct AddEntityParameters
{
	#region Properties
	/// <inheritdoc cref="EntityBase.Index" />
	public required int Index { get; init; }

	/// <inheritdoc cref="ExplorerItemBase.Kind" />
	public required EntityKind Kind { get; init; }

	/// <inheritdoc cref="ExplorerItemBase.Name" />
	public required string Name { get; init; }

	/// <inheritdoc cref="ExplorerItemBase.ParentId" />
	public required Guid? ParentId { get; init; }

	/// <inheritdoc cref="FileEntity.Contents" />
	internal byte[]? FileContents { get; init; }
	#endregion
}
