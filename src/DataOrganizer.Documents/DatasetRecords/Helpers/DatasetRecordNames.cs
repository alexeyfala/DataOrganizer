using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Security.Helpers;

namespace DataOrganizer.Documents.DatasetRecords.Helpers;

/// <summary>
/// Names dataset records the way the screen shows them.
/// </summary>
public static class DatasetRecordNames
{
	#region Methods
	/// <summary>
	/// Returns the name a record shows: the name of a group, the key of a key-value record, the value of a value record or
	/// its mask while the value is hidden.
	/// </summary>
	public static string? GetShownName(DatasetRecordBase record)
	{
		return record switch
		{
			RecordsGroup group => group.Name,
			KeyValueRecord keyValue => keyValue.Key,
			ValueRecord value => SecretMask.Apply(value.Value, value.IsHidden)
		};
	}

	/// <summary>
	/// Returns the key of a record; <c>null</c> for a record of a value alone.
	/// </summary>
	internal static string? GetKey(ValueRecordBase record)
	{
		return record switch
		{
			KeyValueRecord keyValue => keyValue.Key ?? string.Empty,
			ValueRecord => null
		};
	}
	#endregion
}
