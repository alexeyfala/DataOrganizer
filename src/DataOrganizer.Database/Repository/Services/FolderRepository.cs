using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.DbContexts;
using DataOrganizer.Database.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Services;

/// <inheritdoc cref="IFolderRepository" />
internal sealed class FolderRepository : RepositoryBase<FolderEntity>, IFolderRepository
{
	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="FolderRepository" /> class.
	/// </summary>
	public FolderRepository(SqliteDbContext context) : base(context)
	{
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public Task<FolderEntity[]> GetAllAsync() => FindAll().ToArrayAsync();

	/// <inheritdoc />
	public async IAsyncEnumerable<Guid> GetFolderSubtreeIdsAsync(Guid rootId)
	{
		Queue<Guid> queue = new();

		queue.Enqueue(rootId);

		while (queue.TryDequeue(out Guid parentId))
		{
			yield return parentId;

			Guid[] childIds = await FindBy(x => x.ParentId == parentId)
				.Select(x => x.Id)
				.ToArrayAsync()
				.ConfigureAwait(false);

			foreach (Guid childId in childIds)
			{
				queue.Enqueue(childId);
			}
		}
	}

	/// <inheritdoc />
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	public Task<int> RemoveRangeByIdsAsync(Guid[] ids)
	{
		return RemoveRangeByAsync(x => ids.Contains(x.Id), CancellationToken.None);
	}

	/// <inheritdoc />
	public Task<int> UpdatePropertiesAsync(
		Guid id,
		Action<UpdateSettersBuilder<FolderEntity>>[] setters,
		CancellationToken token = default)
	{
		return ExecuteUpdateAsync(x => x.Id == id, setters, token);
	}
	#endregion
}
