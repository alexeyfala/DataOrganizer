using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json.Serialization;

namespace DataOrganizer.Documents.DatasetRecords.Models;

/// <summary>
/// Base of the records of a dataset, written to JSON together with the kind of each record.
/// </summary>
[JsonDerivedType(typeof(KeyValueRecord), "KeyValue")]
[JsonDerivedType(typeof(RecordsGroup), "Group")]
[JsonDerivedType(typeof(ValueRecord), "Value")]
public closed partial class DatasetRecordBase : ObservableObject
{
	#region Properties
	/// <summary>
	/// Note.
	/// </summary>
	[ObservableProperty]
	public partial string? Note { get; set; }

	/// <summary>
	/// Record type.
	/// </summary>
	[JsonIgnore]
	public string Type { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Names <see cref="Type" /> after the type of the record.
	/// </summary>
	private protected DatasetRecordBase() => Type = GetType().Name;
	#endregion
}
