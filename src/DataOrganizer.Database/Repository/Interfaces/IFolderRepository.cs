using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Services;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Interfaces;

/// <summary>
/// Repository for <see cref="FolderEntity" />.
/// </summary>
internal interface IFolderRepository
{
	#region Methods
	/// <inheritdoc cref="RepositoryBase{T}.Add" />
	void Add(FolderEntity entity);

	/// <inheritdoc cref="RepositoryBase{T}.AddRange" />
	void AddRange(IEnumerable<FolderEntity> entities);

	/// <summary>
	/// Returns a complete flat list of <see cref="FolderEntity" /> entities from the database.
	/// </summary>
	Task<FolderEntity[]> GetAllAsync();

	/// <summary>
	/// Returns IDs of the folder and all its nested folders (with BFS algorithm).
	/// </summary>
	IAsyncEnumerable<Guid> GetFolderSubtreeIdsAsync(Guid rootId);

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
		Action<UpdateSettersBuilder<FolderEntity>>[] setters,
		CancellationToken token = default);
	#endregion
}
