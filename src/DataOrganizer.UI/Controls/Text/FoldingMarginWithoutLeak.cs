using Avalonia.Controls;
using AvaloniaEdit.Folding;
using System;
using System.Linq;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// <see cref="FoldingMargin" /> that lets go of the markers it replaces.
/// </summary>
internal sealed class FoldingMarginWithoutLeak : FoldingMargin
{
	#region Properties
	/// <inheritdoc />
	protected override Type StyleKeyOverride { get; } = typeof(FoldingMargin);
	#endregion

	#region Methods
	/// <inheritdoc />
	/// <remarks>
	/// The engine makes itself the parent of every marker and never lets go of the markers it replaces, which then stay in
	/// memory with their styles.
	/// </remarks>
	protected override void OnTextViewVisualLinesChanged()
	{
		foreach (ISetLogicalParent marker in VisualChildren.OfType<ISetLogicalParent>())
		{
			marker.SetParent(null);
		}

		base.OnTextViewVisualLinesChanged();
	}
	#endregion
}
