using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// The layout of the lists of declarations: a short list stands on one line, a long one puts each item on a line of its
/// own.
/// </summary>
internal static class ListLayout
{
	#region Data
	/// <summary>
	/// The most items of a short list of constraints.
	/// </summary>
	private const int MostConstraintsOnOneLine = 1;

	/// <summary>
	/// The most items of a short list of any other kind.
	/// </summary>
	private const int MostItemsOnOneLine = 2;
	#endregion

	#region Methods
	/// <summary>
	/// Describes a token by its file, its line and the text of that line.
	/// </summary>
	public static string Describe(SyntaxToken token) => SymbolDescription.Describe(token.GetLocation(), ReadLine(token).Trim());

	/// <summary>
	/// Tells whether an item of a long list starts on the line where the opening token or the item before it ends, or
	/// stands at another depth than one tab deeper than the line of the opening token.
	/// </summary>
	public static bool HasMisplacedItem(DeclarationList list)
	{
		if (!IsLong(list))
		{
			return false;
		}

		int previousEnd = GetLine(list.Opening);

		string indent = $"{GetIndent(list.Opening)}\t";

		foreach (SyntaxNode item in list.Items)
		{
			SyntaxToken first = item.GetFirstToken();

			if (GetLine(first) <= previousEnd || GetIndent(first) != indent)
			{
				return true;
			}

			previousEnd = SourceSyntax.GetLine(item, item.Span.End);
		}

		return false;
	}

	/// <summary>
	/// Tells whether a token stands on another line than the token before it.
	/// </summary>
	public static bool IsDetached(SyntaxToken token) => GetLine(token) != GetLine(token.GetPreviousToken());

	/// <summary>
	/// Tells whether a short list takes several lines, its opening and closing tokens included.
	/// </summary>
	public static bool IsSpread(DeclarationList list) => !IsLong(list) && GetLine(list.Opening) != GetLine(list.Closing);
	#endregion

	#region Helpers
	/// <summary>
	/// Gets the whitespace that the line of a token starts with.
	/// </summary>
	private static string GetIndent(SyntaxToken token)
	{
		string text = ReadLine(token);

		return text[..(text.Length - text.TrimStart().Length)];
	}

	/// <summary>
	/// Gets the zero-based line a token starts on.
	/// </summary>
	private static int GetLine(SyntaxToken token) => SourceSyntax.GetLine(token.Parent!, token.SpanStart);

	/// <summary>
	/// Gets the most items a short list of the same kind takes.
	/// </summary>
	private static int GetMostOnOneLine(DeclarationList list)
	{
		return list.Items is [TypeParameterConstraintClauseSyntax, ..]
			? MostConstraintsOnOneLine
			: MostItemsOnOneLine;
	}

	/// <summary>
	/// Tells whether a list is long: it has more items than a short one of the same kind takes, or an item of several
	/// lines.
	/// </summary>
	private static bool IsLong(DeclarationList list) => list.Items.Count > GetMostOnOneLine(list) || list.Items.Any(SpansLines);

	/// <summary>
	/// Reads the line a token starts on, without its line end.
	/// </summary>
	private static string ReadLine(SyntaxToken token)
	{
		return token
			.SyntaxTree!
			.GetText()
			.Lines[GetLine(token)]
			.ToString();
	}

	/// <summary>
	/// Tells whether a node ends on another line than it starts.
	/// </summary>
	private static bool SpansLines(SyntaxNode node) => SourceSyntax.GetLine(node, node.SpanStart) != SourceSyntax.GetLine(node, node.Span.End);
	#endregion
}
