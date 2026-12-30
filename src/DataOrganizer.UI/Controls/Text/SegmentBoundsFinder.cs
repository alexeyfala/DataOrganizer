using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// Finds where pieces of text lie in view.
/// </summary>
/// <remarks>
/// The engine's <see cref="BackgroundGeometryBuilder" /> takes seconds for each piece in a line of a million characters.
/// </remarks>
internal static class SegmentBoundsFinder
{
	#region Methods
	/// <summary>
	/// Returns the bounds of the pieces in view, in the coordinates of the view, at least one for each row a piece takes;
	/// a piece hidden in a folded block has none, one of no length has a thin mark.
	/// </summary>
	public static IEnumerable<Rect> Find(TextView textView, IReadOnlyList<SimpleSegment> segments)
	{
		Rect view = new((Point)textView.ScrollOffset, textView.Bounds.Size);

		foreach (VisualLine line in textView.VisualLines)
		{
			double top = line.VisualTop;

			int startColumn = 0;

			foreach (TextLine row in line.TextLines)
			{
				double height = Math.Max(row.Height, textView.DefaultLineHeight);

				if (top < view.Bottom && top + height > view.Top)
				{
					foreach (Rect part in FindInRow(
						segments,
						view,
						row,
						line,
						startColumn,
						textView.EmptyLineSelectionWidth))
					{
						yield return new Rect(
							x: part.X - view.X,
							y: top - view.Y,
							width: part.Width,
							height: height);
					}
				}

				startColumn += row.Length;

				top += height;
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the bounds of the pieces in a row, in the coordinates of the row.
	/// </summary>
	private static IEnumerable<Rect> FindInRow(
		IReadOnlyList<SimpleSegment> segments,
		Rect view,
		TextLine row,
		VisualLine line,
		int startColumn,
		double markWidth)
	{
		SimpleSegment[] text = [.. FindTextInView(
			view,
			row,
			line,
			startColumn)];

		// The last row ends with a mark that is no text, the others with the spaces hidden by the wrap.
		int endColumn = startColumn + row.Length - (row == line.TextLines[^1] ? 1 : row.TrailingWhitespaceLength);

		foreach (SimpleSegment segment in segments)
		{
			if (!text.Any(x => IsIn(segment, x)))
			{
				continue;
			}

			int from = Math.Max(startColumn, line.GetVisualColumn(Math.Max(0, segment.Offset - line.StartOffset)));

			if (segment.Length == 0)
			{
				yield return new Rect(
					x: row.GetDistanceFromCharacterHit(new CharacterHit(from)),
					y: 0.0,
					width: markWidth,
					height: row.Height);

				continue;
			}

			int to = line.GetVisualColumn(segment.EndOffset - line.StartOffset);

			// A piece in a folded block or in the hidden spaces has no length left, and so no bounds.
			foreach (TextBounds bounds in row.GetTextBounds(from, Math.Min(to, endColumn) - from))
			{
				yield return bounds.Rectangle;
			}

			// A piece that goes on in the next row takes the rest of this one, as the selection does.
			if (from <= endColumn && to > endColumn)
			{
				yield return new Rect(
					x: row.Width,
					y: 0.0,
					width: view.Right - row.Width,
					height: row.Height);
			}
		}
	}

	/// <summary>
	/// Returns the pieces of the text of a row that are in view, one for each run of text of one direction.
	/// </summary>
	private static IEnumerable<SimpleSegment> FindTextInView(
		Rect view,
		TextLine row,
		VisualLine line,
		int startColumn)
	{
		foreach (TextBounds run in row.GetTextBounds(startColumn, row.Length))
		{
			if (run.Rectangle.Right < view.Left || run.Rectangle.Left > view.Right)
			{
				continue;
			}

			// The first and the last column of the part in view, where an edge of the view cuts the run.
			int? left = run.Rectangle.Left < view.Left
				? row.GetCharacterHitFromDistance(view.Left).FirstCharacterIndex
				: null;

			int? right = run.Rectangle.Right > view.Right
				? row.GetCharacterHitFromDistance(view.Right).FirstCharacterIndex
				: null;

			bool isLeftToRight = run.FlowDirection == FlowDirection.LeftToRight;

			int first = (isLeftToRight ? left : right)
				?? run.TextRunBounds.Min(static x => x.TextSourceCharacterIndex);

			int last = (isLeftToRight ? right : left)
				?? run.TextRunBounds.Max(static x => x.TextSourceCharacterIndex + x.Length - 1);

			int startOffset = line.GetRelativeOffset(first);

			yield return new SimpleSegment(line.StartOffset + startOffset, line.GetRelativeOffset(last + 1) - startOffset);
		}
	}

	/// <summary>
	/// Determines whether a piece has a part in the text, for a piece of no length also at the edges of the text.
	/// </summary>
	private static bool IsIn(SimpleSegment segment, SimpleSegment text)
	{
		return segment.Length == 0
			? segment.Offset >= text.Offset && segment.Offset <= text.EndOffset
			: segment.Offset < text.EndOffset && segment.EndOffset > text.Offset;
	}
	#endregion
}
