using AvaloniaEdit.Editing;
using System;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// <see cref="TextArea" /> over a <see cref="BoundedTextView" />.
/// </summary>
internal sealed class BoundedTextArea : TextArea
{
	#region Properties
	/// <inheritdoc />
	protected override Type StyleKeyOverride { get; } = typeof(TextArea);
	#endregion

	#region Constructors
	/// <summary>
	/// Sets up the text area over a text view that never scrolls past its content.
	/// </summary>
	public BoundedTextArea() : base(new BoundedTextView())
	{
	}
	#endregion
}
