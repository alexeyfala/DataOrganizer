using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Extensions.Views;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the associated <see cref="InputElement" /> as it is shown: the first time wherever the
/// focus is, as an editor that has just opened; again, as after a switch of tabs, only while the focus is in the tabs or
/// nowhere.
/// </summary>
internal sealed class FocusOnShowBehavior : StyledElementBehavior<InputElement>
{
	#region Data
	/// <summary>
	/// <c>True</c> once the associated element has been shown.
	/// </summary>
	private bool _hasBeenShown;
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnLoaded()
	{
		base.OnLoaded();

		bool isShownAgain = _hasBeenShown;

		_hasBeenShown = true;

		// Posted, so it comes after the tabs move the focus to their header.
		Dispatcher
			.UIThread
			.Post(() => Focus(isShownAgain), DispatcherPriority.Loaded);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the keyboard focus to the associated element; shown again, only while the focus is in the tabs or nowhere.
	/// </summary>
	private void Focus(bool isShownAgain)
	{
		// The focus elsewhere in the window, such as in a tree a tab was closed from, stays where it is.
		if (AssociatedObject is not { } element || (isShownAgain && !element.IsFocusInTabsOrNowhere()))
		{
			return;
		}

		element.Focus();
	}
	#endregion
}
