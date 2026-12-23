using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Interfaces.Database;

/// <summary>
/// Housekeeping of the database file itself.
/// </summary>
internal interface IDbMaintenance
{
	#region Methods
	/// <summary>
	/// Rewrites the database once to drop the free pages left over from before secure deletion was in place.
	/// </summary>
	Task EraseFreePagesOnceAsync();

	/// <summary>
	/// Erases the copies of the database left behind by an interrupted session.
	/// </summary>
	void ErasePendingBackups();
	#endregion
}
