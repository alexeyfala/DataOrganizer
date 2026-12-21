namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Heading of a Markdown text.
/// </summary>
/// <param name="Line">Number of the line of the heading.</param>
/// <param name="Level">Level of the heading, 1 for the top one.</param>
internal readonly record struct MarkdownHeading(int Line, int Level);
