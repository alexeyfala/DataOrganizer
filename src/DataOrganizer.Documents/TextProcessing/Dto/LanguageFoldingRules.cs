namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Rules of folding that several languages share.
/// </summary>
/// <param name="Languages">Identifiers of the languages.</param>
/// <param name="Rules">The rules of folding of each of them.</param>
internal readonly record struct LanguageFoldingRules(string[] Languages, SyntaxFoldingRules Rules);
