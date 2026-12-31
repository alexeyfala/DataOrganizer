using CommunityToolkit.Mvvm.Messaging.Messages;
using DataOrganizer.Documents.DatasetRecords.Models;
using System;
using System.Collections.Generic;

namespace DataOrganizer.Documents.Editor.Messages;

/// <summary>
/// Request for the records of a dataset as its editor shows them; for a dataset that is not open or not loaded yet no one
/// replies.
/// </summary>
public sealed class DatasetRecordsMessage : RequestMessage<IReadOnlyList<DatasetRecordBase>>
{
	#region Properties
	/// <summary>
	/// Identifier of the dataset.
	/// </summary>
	public Guid FileId { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetRecordsMessage" /> class.
	/// </summary>
	internal DatasetRecordsMessage(Guid fileId) => FileId = fileId;
	#endregion
}
