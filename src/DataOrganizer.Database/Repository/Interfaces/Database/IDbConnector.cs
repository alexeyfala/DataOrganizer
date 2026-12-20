using DataOrganizer.Database.Repository.Enums;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Interfaces.Database;

/// <summary>
/// Connects to the database.
/// </summary>
public interface IDbConnector
{
	#region Methods
	/// <summary>
	/// Establishes a connection to the database, creating or migrating it as needed.
	/// Tells apart a file that cannot be opened and a schema that does not match this version;
	/// housekeeping failures are logged and do not affect the result.
	/// </summary>
	Task<DbConnectionStatus> ConnectAsync(CancellationToken token = default);

	/// <inheritdoc cref="IDbContextService.GetDbFilePath" />
	string GetDbFilePath();
	#endregion
}
