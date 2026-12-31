using Avalonia.Controls;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the associated control itself.
/// </summary>
internal sealed class FocusOnSignalBehavior : FocusOnSignalBehaviorBase
{
	#region Methods
	/// <inheritdoc />
	protected override void Focus(Control element) => element.Focus();
	#endregion
}
