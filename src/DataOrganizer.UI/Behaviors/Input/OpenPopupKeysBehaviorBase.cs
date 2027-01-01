using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Xaml.Interactivity;
using System;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Base of the behaviors that take keys pressed in the window of the associated <see cref="Popup" /> while it is open.
/// </summary>
internal abstract class OpenPopupKeysBehaviorBase : Behavior<Popup>
{
	#region Data
	/// <summary>
	/// Window whose keys are listened to while the popup is open.
	/// </summary>
	private Window? _window;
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
	/// <see cref="InputElement.KeyDownEvent" /> handler of the window the popup belongs to.
	/// </summary>
	private void Window_KeyDown(object? sender, KeyEventArgs e)
	{
		if (AssociatedObject is not { IsOpen: true } popup)
		{
			return;
		}

		TakeKey(popup, e);
	}
	#endregion

	#region Methods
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
	/// Listens to the keys of the whole window: a popup opened on hover leaves the focus where it was.
	/// </summary>
	private void StartListening()
	{
		StopListening();

		// The top level of a popup inside another popup is that popup, which the keys pass by while the focus is in the window.
		_window = AssociatedObject?.FindLogicalAncestorOfType<Window>();

		_window?.AddHandler(
			InputElement.KeyDownEvent,
			Window_KeyDown,
			RoutingStrategies.Tunnel);
	}

	/// <summary>
	/// Stops listening to the keys of the window.
	/// </summary>
	private void StopListening()
	{
		_window?.RemoveHandler(InputElement.KeyDownEvent, Window_KeyDown);

		_window = null;
	}
	#endregion
}
