using Avalonia;
using Avalonia.Controls.Primitives;
using AvaloniaEdit.Rendering;
using System;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// <see cref="TextView" /> that never scrolls past the end of its content.
/// </summary>
internal sealed class BoundedTextView : TextView
{
	#region Methods
	/// <inheritdoc />
	/// <remarks>
	/// The engine scrolls past the content for a rectangle that reaches beyond it, and its arrange scrolls back; a mouse
	/// selection held at the end of the text turns the two into an endless loop.
	/// </remarks>
	public override void MakeVisible(Rect rectangle)
	{
		Size extent = ((IScrollable)this).Extent;

		double left = Math.Min(rectangle.Left, extent.Width);

		double top = Math.Min(rectangle.Top, extent.Height);

		double right = Math.Clamp(
			rectangle.Right,
			left,
			extent.Width);

		double bottom = Math.Clamp(
			rectangle.Bottom,
			top,
			extent.Height);

		base.MakeVisible(new Rect(new Point(left, top), new Point(right, bottom)));
	}
	#endregion
}
