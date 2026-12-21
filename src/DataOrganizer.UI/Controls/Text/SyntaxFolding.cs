using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Enums;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Shared.Constants;
using DataOrganizer.UI.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// Folding of the blocks of a text area by the rules of a language, with the margin of their markers.
/// </summary>
internal sealed class SyntaxFolding : IDisposable
{
	#region Properties
	/// <summary>
	/// Document whose blocks fold; the folding serves this document only.
	/// </summary>
	public TextDocument Document { get; }

	/// <summary>
	/// <c>True</c> when a block is folded.
	/// </summary>
	public bool HasFoldedBlocks => _manager.AllFoldings.Any(static x => x.IsFolded);

	/// <summary>
	/// <c>True</c> when a block is unfolded.
	/// </summary>
	public bool HasUnfoldedBlocks => _manager.AllFoldings.Any(static x => !x.IsFolded);

	/// <summary>
	/// Language whose rules find the blocks.
	/// </summary>
	public string Language { get; }
	#endregion

	#region Data
	/// <summary>
	/// The most lines of a hidden text that its tip shows.
	/// </summary>
	private const int MaxTipLineCount = 20;

	/// <summary>
	/// The most characters of a line of a hidden text that its tip shows.
	/// </summary>
	private const int MaxTipLineLength = 120;

	/// <summary>
	/// Margins at the left of the text area, among them the margin of the markers.
	/// </summary>
	private readonly ObservableCollection<Control> _leftMargins;

	/// <summary>
	/// Blocks of the document, with the margin of their markers in the text area.
	/// </summary>
	private readonly FoldingManager _manager;

	/// <summary>
	/// Margin of the markers of the blocks.
	/// </summary>
	private readonly FoldingMarginWithoutLeak _margin;

	/// <summary>
	/// Way of finding the blocks of the language.
	/// </summary>
	private readonly IFoldingStrategy _strategy;

	/// <summary>
	/// View of the text area, where the folded blocks show as boxes.
	/// </summary>
	private readonly TextView _textView;
	#endregion

	#region Constructors
	/// <summary>
	/// Installs the folding into the text area and finds the blocks of its text.
	/// </summary>
	public SyntaxFolding(
		TextArea textArea,
		string language,
		SyntaxFoldingRules rules)
	{
		// The manager takes the document the text area has now and keeps it.
		Document = textArea.Document;

		Language = language;

		_strategy = CreateStrategy(rules, textArea.Options.IndentationSize);

		_textView = textArea.TextView;

		_manager = FoldingManager.Install(textArea);

		_leftMargins = textArea.LeftMargins;

		FoldingMargin installedMargin = _leftMargins
			.OfType<FoldingMargin>()
			.Single(x => x.FoldingManager == _manager);

		_margin = new FoldingMarginWithoutLeak
		{
			// A cursor of its own, as the margin would inherit the I-beam the text area takes on a click.
			Cursor = new Cursor(StandardCursorType.Arrow),
			FoldingManager = _manager
		};

		// The margin of the engine keeps every marker it has ever shown.
		_leftMargins[_leftMargins.IndexOf(installedMargin)] = _margin;

		// The engine folds a block on a press of its marker with any button, of which only the left one gets through.
		_margin.AddHandler(
			InputElement.PointerPressedEvent,
			Margin_PointerPressed,
			RoutingStrategies.Tunnel);

		// The engine unfolds a block on any press of its box, of which only a double click gets through.
		_textView.AddHandler(
			InputElement.PointerPressedEvent,
			TextView_PointerPressed,
			RoutingStrategies.Tunnel);

		// The blocks come with the text.
		Update();
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of the margin, which leaves the folding of a block to the
	/// left button, as in AvalonEdit.
	/// </summary>
	private void Margin_PointerPressed(object? sender, PointerPressedEventArgs e)
	{
		if (e.GetCurrentPoint(_margin).Properties.PointerUpdateKind is PointerUpdateKind.LeftButtonPressed)
		{
			return;
		}

		e.Handled = true;
	}

	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of the text view, which leaves the unfolding of a block to a
	/// double click on its box, as in Visual Studio.
	/// </summary>
	private void TextView_PointerPressed(object? sender, PointerPressedEventArgs e)
	{
		bool isDoubleClick = e.ClickCount == 2
			&& e.GetCurrentPoint(_textView).Properties.PointerUpdateKind is PointerUpdateKind.LeftButtonPressed;

		// Only the second press of a double click goes on to the box, which then unfolds its block.
		if (isDoubleClick || FindBox(e.GetPosition(_textView)) is null)
		{
			return;
		}

		e.Handled = true;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Removes the blocks and their margin from the text area, and the folded text comes back into view.
	/// </summary>
	public void Dispose()
	{
		_textView.RemoveHandler(
			InputElement.PointerPressedEvent,
			TextView_PointerPressed);

		_margin.RemoveHandler(
			InputElement.PointerPressedEvent,
			Margin_PointerPressed);

		FoldingManager.Uninstall(_manager);

		// The manager takes out only the margin it put in.
		_leftMargins.Remove(_margin);
	}

	/// <summary>
	/// Returns the innermost block in view whose lines hold a line; <c>null</c> when no block holds it.
	/// </summary>
	public FoldingSection? FindBlock(int line)
	{
		DocumentLine documentLine = Document.GetLineByNumber(line);

		FoldingSection? found = null;

		// The end of the last folded block, before which a block is hidden in it.
		int hiddenEnd = -1;

		// The blocks come in the order of their starts, so the last one to hold the line is the innermost.
		foreach (FoldingSection block in _manager.AllFoldings)
		{
			if (block.StartOffset > documentLine.EndOffset)
			{
				break;
			}

			if (block.StartOffset < hiddenEnd)
			{
				continue;
			}

			if (block.IsFolded)
			{
				hiddenEnd = block.EndOffset;
			}

			if (block.EndOffset >= documentLine.Offset)
			{
				found = block;
			}
		}

		return found;
	}

	/// <summary>
	/// Returns the outermost folded block that hides an offset; <c>null</c> when the offset is in view.
	/// </summary>
	public FoldingSection? FindFoldedBlock(int offset)
	{
		// The ends of a folded block stay in view, before and after the box of its hidden text.
		return _manager
			.GetFoldingsContaining(offset)
			.Where(x => x.IsFolded && x.StartOffset < offset && offset < x.EndOffset)
			.MinBy(static x => x.StartOffset);
	}

	/// <summary>
	/// Returns the first lines of the text that the box of a folded block hides at a point of the view; <c>null</c> when
	/// no box is there.
	/// </summary>
	public string? FindHiddenText(Point point)
	{
		return FindBox(point) is { } box ? GetHiddenText(Document, box.Offset, box.EndOffset) : null;
	}

	/// <summary>
	/// Folds every block.
	/// </summary>
	public void FoldAll() => SetAllFolded(isFolded: true);

	/// <summary>
	/// Returns the offsets where the folded blocks start, or the unfolded ones, in the order of the text.
	/// </summary>
	public int[] GetBlockStarts(bool isFolded)
	{
		return [.. _manager
			.AllFoldings
			.Where(x => x.IsFolded == isFolded)
			.Select(static x => x.StartOffset)];
	}

	/// <summary>
	/// Folds or unfolds the blocks that start at the offsets and turns the other blocks the other way; an offset where no
	/// block starts is skipped.
	/// </summary>
	public void SetBlocksFolded(IEnumerable<int> starts, bool isFolded)
	{
		// Only the blocks found in the text change, so an offset cannot hide a text that no block holds.
		HashSet<int> listed = [.. starts];

		foreach (FoldingSection block in _manager.AllFoldings)
		{
			block.IsFolded = listed.Contains(block.StartOffset) ? isFolded : !isFolded;
		}
	}

	/// <summary>
	/// Unfolds every block.
	/// </summary>
	public void UnfoldAll() => SetAllFolded(isFolded: false);

	/// <summary>
	/// Finds the blocks anew with a pass over all lines; a folded block that is found again stays folded.
	/// </summary>
	public void Update()
	{
		IEnumerable<NewFolding> foldings = _strategy.CreateNewFoldings(Document, out int firstErrorOffset);

		_manager.UpdateFoldings(foldings, firstErrorOffset);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the way of finding the blocks that the rules name: by headings and comments, by tags and regions, or by
	/// indentation, imports and comments.
	/// </summary>
	private static IFoldingStrategy CreateStrategy(SyntaxFoldingRules rules, int tabSize) => rules.Kind switch
	{
		SyntaxFoldingKind.Headings => new DocumentFoldingAdapter(new CompositeFoldingStrategy(
			new MarkdownFoldingStrategy(rules, tabSize),
			new CommentFoldingStrategy(rules))),
		SyntaxFoldingKind.Tags => new XmlTagFoldingStrategy(rules),
		_ => new DocumentFoldingAdapter(new CompositeFoldingStrategy(
			new IndentFoldingStrategy(rules, tabSize),
			new ImportFoldingStrategy(rules),
			new CommentFoldingStrategy(rules)))
	};

	/// <summary>
	/// Returns the first lines of a hidden text, each cut to a length, with an ellipsis for what is left out.
	/// </summary>
	private static string GetHiddenText(
		TextDocument document,
		int start,
		int end)
	{
		DocumentLine firstLine = document.GetLineByOffset(start);

		// A block that starts at the end of a line hides no text of that line, only its line break.
		if (start == firstLine.EndOffset && firstLine.NextLine is { } nextLine)
		{
			firstLine = nextLine;
		}

		List<string> lines = [];

		for (DocumentLine? line = firstLine; line is not null && line.Offset < end; line = line.NextLine)
		{
			if (lines.Count == MaxTipLineCount)
			{
				lines.Add(Glyphs.HorizontalEllipsis);

				break;
			}

			int from = Math.Max(line.Offset, start);

			int length = Math.Min(line.EndOffset, end) - from;

			lines.Add(length > MaxTipLineLength
				? document.GetText(from, MaxTipLineLength) + Glyphs.HorizontalEllipsis
				: document.GetText(from, length));
		}

		return string.Join('\n', lines);
	}

	/// <summary>
	/// Returns the part of the text that the box of a folded block hides at a point of the view; <c>null</c> when no box is
	/// there.
	/// </summary>
	private SimpleSegment? FindBox(Point point)
	{
		// The visual lines stand in the coordinates of the document, which the view scrolls.
		Point position = point + _textView.ScrollOffset;

		if (_textView.GetVisualLineFromVisualTop(position.Y) is not { } visualLine)
		{
			return null;
		}

		int column = visualLine.GetVisualColumnFloor(position);

		// The element under the point, found the way the view finds the one that a click goes to.
		if (visualLine
			.Elements
			.FirstOrDefault(x => x.VisualColumn + x.VisualLength > column) is not { } element)
		{
			return null;
		}

		int start = visualLine.StartOffset + element.RelativeTextOffset;

		// The box is the only element that starts where a folded block does, as it takes the whole text of the block.
		if (!_manager
			.GetFoldingsAt(start)
			.Any(static x => x.IsFolded))
		{
			return null;
		}

		return new SimpleSegment(start, element.DocumentLength);
	}

	/// <summary>
	/// Folds or unfolds every block.
	/// </summary>
	private void SetAllFolded(bool isFolded)
	{
		foreach (FoldingSection block in _manager.AllFoldings)
		{
			block.IsFolded = isFolded;
		}
	}
	#endregion
}
