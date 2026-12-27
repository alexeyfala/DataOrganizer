using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Extensions.Views;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus to the associated <see cref="InputElement" /> as it is shown, while
/// <see cref="FocusExtensions.CanTakeFocus" /> allows it; the first time from elsewhere in the window too.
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

		bool isFirstShow = !_hasBeenShown;

		_hasBeenShown = true;

		// Posted, so it comes after the tabs move the focus to their header.
		Dispatcher
			.UIThread
			.Post(() => Focus(fromElsewhere: isFirstShow), DispatcherPriority.Loaded);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the keyboard focus to the associated element while it may take it.
	/// </summary>
	private void Focus(bool fromElsewhere)
	{
		if (AssociatedObject is not { } element || !element.CanTakeFocus(fromElsewhere))
		{
			return;
		}

		element.Focus();
	}
	#endregion
}
