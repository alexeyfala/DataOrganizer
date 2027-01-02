using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Activates the window of the associated <see cref="Popup" /> on a press inside it: on Windows such a press takes the
/// keyboard away from the active program, and Avalonia gives it to no window.
/// </summary>
internal sealed class ActivateWindowOnPopupPressBehavior : Behavior<Popup>
{
	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerPressed(PointerPressedEventArgs e)
	{
		// The top level of a popup inside another popup is that popup, so the window is found by the logical tree.
		if (AssociatedObject?.FindLogicalAncestorOfType<Window>() is not { IsActive: false } window)
		{
			return;
		}

		window.Activate();
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		// The activation gives the focus back to the window, so it comes before the pressed control takes the focus.
		AssociatedObject?
			.GetObservable(InputElement.PointerPressedEvent, RoutingStrategies.Tunnel)
			.Subscribe(AssociatedObject_PointerPressed)
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		// Clear, not Dispose: the next OnAttached subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}
	#endregion
}
