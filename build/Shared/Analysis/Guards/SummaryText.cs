using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DataOrganizer.Build;

/// <summary>
/// Reads the summary of a declaration as Markdown.
/// </summary>
internal static partial class SummaryText
{
	#region Methods
	/// <summary>
	/// Gives the summary on one line, with its code and references as code; empty for a declaration without one.
	/// </summary>
	public static string Read(MemberDeclarationSyntax declaration)
	{
		string comment = string.Concat(declaration
			.GetLeadingTrivia()
			.Where(static x => x.GetStructure() is DocumentationCommentTriviaSyntax)
			.Select(static x => x.ToFullString()));

		XElement documentation = XElement.Parse($"<doc>{LineStartRegex().Replace(comment, string.Empty)}</doc>");

		return documentation.Element("summary") is { } summary ? Write(summary).Trim() : string.Empty;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// The start of a line of a documentation comment.
	/// </summary>
	[GeneratedRegex(@"^\s*///", RegexOptions.Multiline)]
	private static partial Regex LineStartRegex();

	/// <summary>
	/// A run of whitespace, line breaks included.
	/// </summary>
	[GeneratedRegex(@"\s+")]
	private static partial Regex WhitespaceRegex();

	/// <summary>
	/// Gives a node of a summary as Markdown.
	/// </summary>
	private static string Write(XNode node)
	{
		return node switch
		{
			XText text => MarkdownText.Escape(WhitespaceRegex().Replace(text.Value, " ")),
			XElement { Name.LocalName: "c" } code => MarkdownText.Code(WhitespaceRegex().Replace(code.Value, " ")),

			// A reference: see, seealso, paramref or typeparamref.
			XElement { FirstAttribute: { } name } => MarkdownText.Code(name.Value),
			XElement element => string.Concat(element.Nodes().Select(Write)),
			_ => string.Empty
		};
	}
	#endregion
}
