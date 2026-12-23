using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Enums;
using DataOrganizer.Database.Repository.Services;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Interfaces;

/// <summary>
/// Repository for <see cref="FileEntity" />.
/// </summary>
internal interface IFileRepository
{
	#region Methods
	/// <inheritdoc cref="RepositoryBase{T}.Add" />
	void Add(FileEntity entity);

	/// <inheritdoc cref="RepositoryBase{T}.AddRange" />
	void AddRange(IEnumerable<FileEntity> entities);

	/// <summary>
	/// Returns a complete flat list of <see cref="FileEntity" /> entities from the database,
	/// additionally loading the optional (heavy) properties specified in <paramref name="optionalProperties" />.
	/// </summary>
	/// <param name="optionalProperties">Bitwise combination of optional properties to include in the result.</param>
	/// <param name="token">Cancellation token.</param>
	Task<FileEntity[]> GetAllAsync(OptionalFileProperties optionalProperties, CancellationToken token = default);

	/// <summary>
	/// Returns value from <see cref="FileEntity.Contents" />.
	/// </summary>
	Task<byte[]?> GetContentsAsync(Guid id, CancellationToken token = default);

	/// <summary>
	/// Returns the stored editor state of a file.
	/// </summary>
	Task<string?> GetEditorStateAsync(Guid id);

	/// <summary>
	/// Returns file IDs by parent IDs.
	/// </summary>
	Task<Guid[]> GetFileIdsAsync(Guid[] parentIds);

	/// <summary>
	/// Removes entity from the database by Id.
	/// </summary>
	Task<int> RemoveAsync(Guid id);

	/// <summary>
	/// Removes entities from the database by IDs.
	/// </summary>
	Task<int> RemoveRangeByIdsAsync(Guid[] ids);

	/// <summary>
	/// Updates the specified properties of the entity with the given <paramref name="id" />.
	/// </summary>
	/// <param name="id">Identifier of the entity to update.</param>
	/// <param name="setters">Property setters, e.g. <c>b =&gt; b.SetProperty(x =&gt; x.Name, "value")</c>.</param>
	/// <param name="token">Cancellation token.</param>
	/// <returns>The number of rows affected (0 if the entity does not exist, otherwise 1).</returns>
	Task<int> UpdatePropertiesAsync(
		Guid id,
		Action<UpdateSettersBuilder<FileEntity>>[] setters,
		CancellationToken token = default);
	#endregion
}
