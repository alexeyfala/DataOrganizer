using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Closes the associated <see cref="Popup" /> on <see cref="Key.Escape" />, wherever the focus is in its window.
/// </summary>
internal sealed class ClosePopupOnEscapeBehavior : OpenPopupKeysBehaviorBase
{
	#region Methods
	/// <inheritdoc />
	protected override void TakeKey(Popup popup, KeyEventArgs e)
	{
		if (e.Key != Key.Escape)
		{
			return;
		}

		popup.Close();

		e.Handled = true;
	}
	#endregion
}
