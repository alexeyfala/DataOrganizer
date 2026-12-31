namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Match in the note of a folder, a file or a dataset itself.
/// </summary>
/// <param name="Match">First match in the note.</param>
public sealed record ObjectNoteMatch(TextMatch Match) : ContentMatchBase;
