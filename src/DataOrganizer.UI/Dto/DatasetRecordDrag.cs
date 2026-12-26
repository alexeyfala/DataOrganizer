using DataOrganizer.Documents.DatasetRecords.Models;

namespace DataOrganizer.UI.Dto;

/// <summary>
/// Drag of a dataset record, shared by the place it starts at and the place it is dropped at.
/// </summary>
internal sealed class DatasetRecordDrag
{
	#region Properties
	/// <summary>
	/// <c>True</c> once a dataset editor has taken the record.
	/// </summary>
	public bool IsAccepted { get; set; }

	/// <summary>
	/// The dragged record.
	/// </summary>
	public required DatasetRecordBase Record { get; init; }
	#endregion
}
