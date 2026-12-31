using DataOrganizer.Documents.DatasetRecords.Models;

namespace DataOrganizer.UI.Dto;

/// <summary>
/// Record to show in the list of a dataset.
/// </summary>
/// <param name="Record">The record or the group.</param>
/// <param name="NotePlace">Piece of its note to open the note at; <c>null</c> keeps the note closed.</param>
internal sealed record ShownRecord(DatasetRecordBase Record, TextPlace? NotePlace);
