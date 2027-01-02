using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Base of the behaviors that take keys pressed in the window of the associated <see cref="Popup" /> while it is open.
/// </summary>
internal abstract class OpenPopupKeysBehaviorBase : Behavior<Popup>
{
	#region Data
	/// <summary>
	/// Subscription to the keys of the window while the popup is open.
	/// </summary>
	private readonly SerialDisposable _keysSubscription = new();

	/// <summary>
	/// Subscriptions to the associated popup while the behavior is attached.
	/// </summary>
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Popup.Closed" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Closed() => StopListening();

	/// <summary>
	/// <see cref="Popup.Opened" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Opened() => StartListening();

	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of the window the popup belongs to.
	/// </summary>
	private void Window_KeyDown(KeyEventArgs e)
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

		if (AssociatedObject is not { } popup)
		{
			return;
		}

		Observable
			.FromEventPattern<EventHandler, EventArgs>(
				x => popup.Opened += x,
				x => popup.Opened -= x)
			.Subscribe(_ => AssociatedObject_Opened())
			.DisposeWith(_subscriptions);

		Observable
			.FromEventPattern<EventHandler<EventArgs>, EventArgs>(
				x => popup.Closed += x,
				x => popup.Closed -= x)
			.Subscribe(_ => AssociatedObject_Closed())
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		StopListening();

		// Clear, not Dispose: the next OnAttached subscribes into the same _subscriptions.
		_subscriptions.Clear();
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
		// The top level of a popup inside another popup is that popup, which the keys pass by while the focus is in the window.
		_keysSubscription.Disposable = AssociatedObject?
			.FindLogicalAncestorOfType<Window>()?
			.GetObservable(InputElement.KeyDownEvent, RoutingStrategies.Tunnel)
			.Subscribe(Window_KeyDown);
	}

	/// <summary>
	/// Stops listening to the keys of the window.
	/// </summary>
	private void StopListening() => _keysSubscription.Disposable = null;
	#endregion
}
