using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Helpers.Views;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Keeps a right click from changing the selection of the associated control,
/// by handling the press before it reaches the control itself.
/// </summary>
internal sealed class DisableRightClickSelectionBehavior : Behavior<Interactive>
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
		// A press inside a popup of the control is left to the popup, whose light dismiss closes a menu open in it.
		if (AssociatedObject is null
			|| !e.Properties.IsRightButtonPressed
			|| !InputSourceHelper.IsFromVisualSubtree(AssociatedObject, e.Source))
		{
			return;
		}

		e.Handled = true;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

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
