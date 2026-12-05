using DataOrganizer.Documents.DatasetRecords.Models;
using System.Collections.ObjectModel;

namespace DataOrganizer.Documents.DatasetRecords.Dto;

/// <summary>
/// A collection of dataset records and the new order of its records.
/// </summary>
/// <param name="Records">Collection to reorder.</param>
/// <param name="Order">Records of the collection in their new order.</param>
internal sealed record DatasetRecordOrder(ObservableCollection<DatasetRecordBase> Records, DatasetRecordBase[] Order);
