using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// Finds the occurrences of the selected text by the rules common to the highlight and the scroll marks.
/// </summary>
internal static class SelectionOccurrenceFinder
{
	#region Methods
	/// <summary>
	/// Finds the occurrences of the selected text in the whole lines between two offsets of the document, the selection
	/// itself included.
	/// </summary>
	public static IEnumerable<SimpleSegment> Find(
		TextDocument document,
		Selection selection,
		int start,
		int end)
	{
		// Only a piece of one line is looked for.
		if (selection is RectangleSelection
			|| selection.IsMultiline
			|| selection.SurroundingSegment is not { Length: > 0 } selected)
		{
			return [];
		}

		string text = document.GetText(selected);

		if (string.IsNullOrWhiteSpace(text))
		{
			return [];
		}

		DocumentLine line = document.GetLineByOffset(selected.Offset);

		TextQuery query = new()
		{
			Text = text,

			// A selected word matches whole words only, any other piece matches inside words too.
			WholeWord = TextQueryFinder.IsWord(
				document.GetText(line),
				selected.Offset - line.Offset,
				selected.Length)
		};

		return TextQueryFinder
			.Find(document.GetText(start, end - start), query)
			.Select(x => new SimpleSegment(start + x, text.Length));
	}
	#endregion
}
