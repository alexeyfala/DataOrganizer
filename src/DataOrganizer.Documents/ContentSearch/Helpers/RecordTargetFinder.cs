using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Dto;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.Documents.ContentSearch.Helpers;

/// <summary>
/// Finds what the content search has found in a dataset among its records as they are now.
/// </summary>
public static class RecordTargetFinder
{
	#region Methods
	/// <summary>
	/// Returns the record of <paramref name="target" />: the nearest match of the same kind and name, else the nearest match
	/// of any other, both by the place; without a query, the nearest group of the same name. <c>null</c> when there is none.
	/// </summary>
	public static DatasetRecordBase? Find(IEnumerable<DatasetRecordBase> records, RecordTarget target)
	{
		return DatasetRecordTree
			.FlattenInOrder(records)
			.Index()
			.Where(x => target.Query is { } query ? DatasetMatchFinder.IsMatch(x.Item, query) : IsSame(x.Item, target))
			.OrderByDescending(x => IsSame(x.Item, target))
			.ThenBy(x => Math.Abs(x.Index - target.Position))
			.Select(static x => x.Item)
			.FirstOrDefault();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Whether <paramref name="record" /> is of the kind of <paramref name="target" /> and has its name.
	/// </summary>
	private static bool IsSame(DatasetRecordBase record, RecordTarget target)
	{
		return record switch
		{
			RecordsGroup group => target.IsGroup && string.Equals(group.Name, target.Name, StringComparison.Ordinal),
			ValueRecordBase value => !target.IsGroup && string.Equals(DatasetRecordNames.GetKey(value), target.Name, StringComparison.Ordinal)
		};
	}
	#endregion
}
