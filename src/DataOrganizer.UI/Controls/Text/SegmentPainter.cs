using Avalonia;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using System.Collections.Generic;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// Paints the background of pieces of text.
/// </summary>
internal static class SegmentPainter
{
	#region Methods
	/// <summary>
	/// Paints the parts of the pieces that are in view.
	/// </summary>
	public static void Paint(
		TextView textView,
		DrawingContext drawingContext,
		IBrush? brush,
		IReadOnlyList<SimpleSegment> segments)
	{
		// Without pieces the visible lines may be invalid.
		if (segments.Count == 0)
		{
			return;
		}

		foreach (Rect bounds in SegmentBoundsFinder.Find(textView, segments))
		{
			// A builder per piece keeps the pieces on adjacent lines from joining into one shape.
			BackgroundGeometryBuilder builder = new()
			{
				AlignToWholePixels = true
			};

			builder.AddRectangle(textView, bounds);

			if (builder.CreateGeometry() is not { } geometry)
			{
				continue;
			}

			drawingContext.DrawGeometry(
				brush,
				null,
				geometry);
		}
	}
	#endregion
}
