using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.Search;
using DataOrganizer.UI.Dto;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// Paints in the visible lines the matches of the open search panel of an editor, in place of the renderer of the panel.
/// </summary>
/// <remarks>
/// The renderer of the panel hangs the application on thousands of matches in a very long line.
/// </remarks>
internal sealed class SearchMatchRenderer : IBackgroundRenderer
{
	#region Properties
	/// <inheritdoc />
	public KnownLayer Layer => KnownLayer.Background;
	#endregion

	#region Data
	/// <summary>
	/// Editor whose search panel is followed.
	/// </summary>
	private readonly TextEditor _editor;

	/// <summary>
	/// Matches of <see cref="_query" /> in the whole text.
	/// </summary>
	private SimpleSegment[] _matches = [];

	/// <summary>
	/// Query looked for last; <c>null</c> while there is nothing to look for.
	/// </summary>
	private SearchPanelQuery? _query;

	/// <summary>
	/// Version of the text searched last, which changes with each edit and differs between documents.
	/// </summary>
	private ITextSourceVersion? _version;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the search panel of <paramref name="editor" />.
	/// </summary>
	public SearchMatchRenderer(TextEditor editor) => _editor = editor;
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Draw(TextView textView, DrawingContext drawingContext)
	{
		SegmentPainter.Paint(
			textView,
			drawingContext,
			_editor.SearchResultsBrush,
			[.. FindMatches(textView)]);
	}

	/// <summary>
	/// Returns the matches in the visible lines, none while the search panel is closed.
	/// </summary>
	internal IEnumerable<SimpleSegment> FindMatches(TextView textView)
	{
		UpdateMatches(textView.Document);

		if (_matches.Length == 0)
		{
			return [];
		}

		int start = textView
			.VisualLines[0]
			.FirstDocumentLine
			.Offset;

		int end = textView
			.VisualLines[^1]
			.LastDocumentLine
			.EndOffset;

		return _matches.Where(x => x.Offset <= end && x.EndOffset >= start);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds all matches of a query by the search of the panel itself.
	/// </summary>
	private static IEnumerable<SimpleSegment> FindAll(TextDocument document, SearchPanelQuery query)
	{
		ISearchStrategy strategy;

		try
		{
			strategy = SearchStrategyFactory.Create(
				query.Pattern,
				!query.MatchCase,
				query.WholeWords,
				query.UseRegex ? SearchMode.RegEx : SearchMode.Normal);
		}
		catch (SearchPatternException)
		{
			// A regular expression still being typed matches nothing, as in the panel.
			return [];
		}

		return strategy
			.FindAll(document, 0, document.TextLength)
			.Select(static x => new SimpleSegment(x.Offset, x.Length));
	}

	/// <summary>
	/// Returns what the search panel looks for, or <c>null</c> while it is closed or its box is empty.
	/// </summary>
	private SearchPanelQuery? GetQuery()
	{
		if (_editor.SearchPanel is not { IsOpened: true } panel
			|| string.IsNullOrEmpty(panel.SearchPattern))
		{
			return null;
		}

		return new SearchPanelQuery
		{
			MatchCase = panel.MatchCase,
			Pattern = panel.SearchPattern,
			UseRegex = panel.UseRegex,
			WholeWords = panel.WholeWords
		};
	}

	/// <summary>
	/// Searches the whole text again once the query or the text has changed.
	/// </summary>
	private void UpdateMatches(TextDocument? document)
	{
		SearchPanelQuery? query = GetQuery();

		if (query == _query && document?.Version == _version)
		{
			return;
		}

		_query = query;

		_version = document?.Version;

		_matches = document is not null && query is not null
			? [.. FindAll(document, query)]
			: [];
	}
	#endregion
}
