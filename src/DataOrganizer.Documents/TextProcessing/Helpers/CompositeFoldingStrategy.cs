using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Enums;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.Documents.TextProcessing.Helpers;

/// <summary>
/// Joins the blocks of several ways over one reading of the text, and the blocks found in it before, with one block per
/// line and no block that crosses another.
/// </summary>
public sealed class CompositeFoldingStrategy
{
	#region Data
	/// <summary>
	/// Ways of finding the blocks, in the order that decides between two blocks with the same bounds.
	/// </summary>
	private readonly ILineFoldingStrategy[] _strategies;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="CompositeFoldingStrategy" /> class.
	/// </summary>
	internal CompositeFoldingStrategy(params ILineFoldingStrategy[] strategies)
	{
		_strategies = strategies;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Creates the strategy with the ways that the rules of a language name, for a tab of the given width, which must be
	/// positive: headings and comments, regions alone, or indentation, imports and comments.
	/// </summary>
	public static CompositeFoldingStrategy Create(SyntaxFoldingRules rules, int tabSize) => rules.Kind switch
	{
		SyntaxFoldingKind.Headings => new(
			new MarkdownFoldingStrategy(rules, tabSize),
			new CommentFoldingStrategy(rules)),
		// The elements and the comments come from a parser, which joins its blocks with the regions.
		SyntaxFoldingKind.Tags => new(new MarkerFoldingStrategy(rules)),
		_ => new(
			new IndentFoldingStrategy(rules, tabSize),
			new ImportFoldingStrategy(rules),
			new CommentFoldingStrategy(rules))
	};

	/// <summary>
	/// Returns the blocks of a text sorted by their start: those of the ways, joined with the blocks found in the text
	/// before, such as those of a parser, which come before those of the ways.
	/// </summary>
	public IReadOnlyList<TextFolding> CreateNewFoldings(string text, IEnumerable<TextFolding> foundBlocks)
	{
		using FoldingText lines = new(text);

		// Of the blocks that start together the outer one comes first, and the sort keeps the order of the ways for the rest.
		IEnumerable<TextFolding> blocks = foundBlocks
			.Concat(_strategies.SelectMany(x => x.CreateNewFoldings(lines)))
			.OrderBy(static x => x.StartOffset)
			.ThenByDescending(static x => x.EndOffset);

		return SelectNested(lines, blocks);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the blocks, sorted by their start, that start first on their lines and nest in each other.
	/// </summary>
	private static List<TextFolding> SelectNested(FoldingText text, IEnumerable<TextFolding> blocks)
	{
		List<TextFolding> selected = [];

		// The ends of the selected blocks that hold the start of the next one, the innermost on top.
		Stack<int> openEnds = [];

		int lastLine = 0;

		foreach (TextFolding block in blocks)
		{
			int line = text.GetLineNumber(block.StartOffset);

			// The margin marks the first block of a line alone, and the chord toggles that block too.
			if (line == lastLine)
			{
				continue;
			}

			// A block that starts where another ends does not cross it.
			while (openEnds.Count > 0 && openEnds.Peek() <= block.StartOffset)
			{
				openEnds.Pop();
			}

			// A block that starts inside an open one and ends after it would cross it.
			if (openEnds.Count > 0 && block.EndOffset > openEnds.Peek())
			{
				continue;
			}

			selected.Add(block);

			openEnds.Push(block.EndOffset);

			lastLine = line;
		}

		return selected;
	}
	#endregion
}
