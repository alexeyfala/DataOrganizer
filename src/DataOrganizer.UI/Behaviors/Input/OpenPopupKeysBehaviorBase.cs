using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using System;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Base of the behaviors that take keys pressed around the associated <see cref="Popup" /> while it is open.
/// </summary>
internal abstract class OpenPopupKeysBehaviorBase : Behavior<Popup>
{
	#region Data
	/// <summary>
	/// Top level whose keys are listened to while the popup is open.
	/// </summary>
	private TopLevel? _topLevel;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Popup.Closed" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Closed(object? sender, EventArgs e) => StopListening();

	/// <summary>
	/// <see cref="Popup.Opened" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Opened(object? sender, EventArgs e) => StartListening();

	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of the top level.
	/// </summary>
	private void TopLevel_KeyDown(object? sender, KeyEventArgs e)
	{
		if (AssociatedObject is not { IsOpen: true } popup)
		{
			return;
		}

		TakeKey(popup, e);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Returns the top level whose keys are listened to, the one the popup lies in by default.
	/// </summary>
	protected virtual TopLevel? FindKeySource(Popup popup) => TopLevel.GetTopLevel(popup);

	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?.Opened += AssociatedObject_Opened;

		AssociatedObject?.Closed += AssociatedObject_Closed;
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		StopListening();

		AssociatedObject?.Opened -= AssociatedObject_Opened;

		AssociatedObject?.Closed -= AssociatedObject_Closed;
	}

	/// <summary>
	/// Takes a key pressed while <paramref name="popup" /> is open, before the focused element gets it.
	/// </summary>
	protected abstract void TakeKey(Popup popup, KeyEventArgs e);
	#endregion

	#region Helpers
	/// <summary>
	/// Listens to the keys of the top level: a popup opened on hover leaves the focus where it was.
	/// </summary>
	private void StartListening()
	{
		StopListening();

		_topLevel = AssociatedObject is { } popup
			? FindKeySource(popup)
			: null;

		_topLevel?.AddHandler(
			InputElement.KeyDownEvent,
			TopLevel_KeyDown,
			RoutingStrategies.Tunnel);
	}

	/// <summary>
	/// Stops listening to the keys of the top level.
	/// </summary>
	private void StopListening()
	{
		_topLevel?.RemoveHandler(InputElement.KeyDownEvent, TopLevel_KeyDown);

		_topLevel = null;
	}
	#endregion
}
