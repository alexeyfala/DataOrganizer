namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Place where a block comment closes.
/// </summary>
/// <param name="Line">Number of the line the comment closes on.</param>
/// <param name="EndOffset">Offset in the text right after the token that closes the comment.</param>
internal readonly record struct BlockCommentEnd(int Line, int EndOffset);
