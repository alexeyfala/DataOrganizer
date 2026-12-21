using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Interfaces;

/// <summary>
/// Repository for <see cref="HotkeyEntity" />.
/// </summary>
internal interface IHotkeysRepository
{
	#region Methods
	/// <inheritdoc cref="RepositoryBase{T}.Add" />
	void Add(HotkeyEntity entity);

	/// <summary>
	/// Removes entities from the database by owner ID.
	/// </summary>
	Task<int> RemoveRangeByOwnerIdAsync(Guid ownerId, CancellationToken token = default);

	/// <summary>
	/// Removes entities from the database by owner IDs.
	/// </summary>
	Task<int> RemoveRangeByOwnerIdsAsync(Guid[] ownerIds);
	#endregion
}
