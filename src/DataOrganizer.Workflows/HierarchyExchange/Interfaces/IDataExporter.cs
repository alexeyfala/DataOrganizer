using DataOrganizer.Hierarchy.Dto;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.HierarchyExchange.Interfaces;

/// <summary>
/// Writes the folders and files of the database into a file the user chooses.
/// </summary>
public interface IDataExporter
{
	#region Methods
	/// <summary>
	/// Exports every object; the file picker shows the counts of <paramref name="hierarchy" />.
	/// </summary>
	Task ExportDataAsync(IEnumerable<ExplorerItemDtoBase> hierarchy);

	/// <summary>
	/// Exports the objects whose identifiers are in <paramref name="ids" />; the file picker shows their counts, taken from
	/// <paramref name="hierarchy" />.
	/// </summary>
	Task ExportPartAsync(IEnumerable<ExplorerItemDtoBase> hierarchy, IReadOnlySet<Guid> ids);
	#endregion
}
