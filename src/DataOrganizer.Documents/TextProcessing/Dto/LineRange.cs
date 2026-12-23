namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Lines of a block of a text, from its first to its last.
/// </summary>
/// <param name="Start">Number of the first line.</param>
/// <param name="End">Number of the last line.</param>
internal readonly record struct LineRange(int Start, int End);
