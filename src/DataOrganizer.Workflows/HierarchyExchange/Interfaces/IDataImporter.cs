using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Workflows.HierarchyExchange.Dto;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.HierarchyExchange.Interfaces;

/// <summary>
/// Reads folders and files into the database from a file the user chooses.
/// </summary>
internal interface IDataImporter
{
	#region Methods
	/// <summary>
	/// Adds the objects of a file the user chooses to the database, or puts them in place of its objects; <c>null</c> when
	/// nothing is imported.
	/// </summary>
	/// <remarks>
	/// It takes no cancellation: the import changes the database in several steps, a stop between them would leave it half
	/// changed, and the rollback to the copy has to run to its end.
	/// </remarks>
	Task<ImportDataResult?> ImportDataAsync(IReadOnlyCollection<ExplorerItemDtoBase> hierarchy);
	#endregion
}
