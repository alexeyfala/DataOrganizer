using Avalonia.Controls;
using DataOrganizer.UI.Views;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the text of the associated <see cref="DocumentEditorView" />, in its active half.
/// </summary>
internal sealed class FocusDocumentOnSignalBehavior : FocusOnSignalBehaviorBase
{
	#region Methods
	/// <inheritdoc />
	protected override void Focus(Control element)
	{
		if (element is not DocumentEditorView view)
		{
			return;
		}

		view.FocusText();
	}
	#endregion
}
