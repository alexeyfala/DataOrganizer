using DataOrganizer.Documents.DatasetRecords.Models;
using System;
using System.Collections.Generic;

namespace DataOrganizer.Documents.Editor.Messages;

/// <summary>
/// Notification raised when the user may have hidden values of an open dataset, before the change is saved.
/// </summary>
/// <param name="FileId">Identifier of the dataset.</param>
/// <param name="Records">Records of the dataset as the editor shows them.</param>
public sealed record DatasetValuesHiddenMessage(Guid FileId, IReadOnlyList<DatasetRecordBase> Records);
