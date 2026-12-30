namespace DataOrganizer.UI.Dto;

/// <summary>
/// Piece of the text of a document.
/// </summary>
/// <param name="Start">Offset where the piece starts.</param>
/// <param name="Length">Number of characters in the piece.</param>
internal readonly record struct TextPlace(int Start, int Length);
