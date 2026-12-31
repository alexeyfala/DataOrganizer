using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;

namespace DataOrganizer.Documents.DatasetRecords.Helpers;

/// <summary>
/// Reads the stored contents of a dataset.
/// </summary>
public static class DatasetContents
{
	#region Methods
	/// <summary>
	/// Reads the records from <paramref name="contents" />; a dataset never written holds none.
	/// </summary>
	public static DatasetRecordBase[] Read(IJsonSerializer jsonSerializer, byte[] contents)
	{
		return contents.IsEmpty()
			? []
			: jsonSerializer
				.Deserialize<DatasetRecordBase[]>(contents)
				.AsNotNull();
	}
	#endregion
}
