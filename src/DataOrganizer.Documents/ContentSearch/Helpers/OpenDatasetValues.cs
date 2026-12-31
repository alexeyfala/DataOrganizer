using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using System;
using System.Collections.Generic;

namespace DataOrganizer.Documents.ContentSearch.Helpers;

/// <summary>
/// Values that an open dataset shows, to compare with the ones found in it.
/// </summary>
public sealed class OpenDatasetValues
{
	#region Data
	/// <summary>
	/// Records of the dataset by their places, a group before its own records.
	/// </summary>
	private readonly DatasetRecordBase[] _records;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the records of the open dataset as they stand.
	/// </summary>
	public OpenDatasetValues(IReadOnlyList<DatasetRecordBase> records) => _records = [.. DatasetRecordTree.FlattenInOrder(records)];
	#endregion

	#region Methods
	/// <summary>
	/// Whether the dataset still shows <paramref name="value" /> at <paramref name="position" /> under the same
	/// <paramref name="key" />: a value hidden, moved or edited since is not shown.
	/// </summary>
	public bool Shows(
		int position,
		string? key,
		string value)
	{
		return position < _records.Length
			&& _records[position] is ValueRecordBase { IsHidden: false } record
			&& string.Equals(record.Value, value, StringComparison.Ordinal)
			&& string.Equals(DatasetRecordNames.GetKey(record), key, StringComparison.Ordinal);
	}
	#endregion
}
