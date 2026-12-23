using DataOrganizer.Documents.TextProcessing.Enums;
using System.Text.RegularExpressions;

namespace DataOrganizer.Documents.TextProcessing.Dto;

/// <summary>
/// Rules of a language for folding its text, taken from its settings and from its profile.
/// </summary>
public sealed record SyntaxFoldingRules
{
	#region Properties
	/// <summary>
	/// Token that closes a block comment; <c>null</c> when the language has no block comments.
	/// </summary>
	public string? BlockCommentEnd { get; init; }

	/// <summary>
	/// Token that opens a block comment; <c>null</c> when the language has no block comments.
	/// </summary>
	public string? BlockCommentStart { get; init; }

	/// <summary>
	/// Pattern of the line that closes a marked block; <c>null</c> when the language marks no blocks.
	/// </summary>
	public Regex? EndMarker { get; init; }

	/// <summary>
	/// <c>True</c> for a language of the off-side rule, whose blocks leave the blank lines after them to the next block.
	/// </summary>
	public bool IsOffSide { get; init; }

	/// <summary>
	/// How the blocks of the language are found.
	/// </summary>
	public SyntaxFoldingKind Kind { get; init; }

	/// <summary>
	/// Pattern of the token that opens a line comment, matched at the start of a text; <c>null</c> when the language has
	/// no line comments.
	/// </summary>
	public Regex? LineComment { get; init; }

	/// <summary>
	/// Pattern of the line that opens a marked block; <c>null</c> when the language marks no blocks.
	/// </summary>
	public Regex? StartMarker { get; init; }

	/// <summary>
	/// Pattern of a line that holds a directive to the compiler, such as a condition of the preprocessor or an attribute;
	/// <c>null</c> when the language has no such lines.
	/// </summary>
	internal Regex? DirectiveLine { get; init; }

	/// <summary>
	/// Token that opens a line of a documentation comment of XML, such as <c>///</c>; <c>null</c> when the language has no
	/// such comments.
	/// </summary>
	internal string? DocComment { get; init; }

	/// <summary>
	/// Pattern of the text of a line that ends the block above it with a word or a tag alone, such as <c>End Sub</c> or
	/// <c>&lt;/div&gt;</c>; <c>null</c> when the language has no such lines.
	/// </summary>
	internal Regex? EndLine { get; init; }

	/// <summary>
	/// Pattern of a line that starts an import statement, such as a using directive; <c>null</c> when the imports of the
	/// language do not fold as a run.
	/// </summary>
	internal Regex? ImportLine { get; init; }

	/// <summary>
	/// Pattern of a line of a directive that stays out of the indentation of the code, such as a condition of the
	/// preprocessor at the start of a line; <c>null</c> when the language has no such lines.
	/// </summary>
	internal Regex? PreprocessorLine { get; init; }
	#endregion
}
