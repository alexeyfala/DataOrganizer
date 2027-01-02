using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Opens the <see cref="Control.ContextFlyout" /> of the associated control on a double click.
/// </summary>
internal sealed class ShowContextFlyoutOnDoubleTapBehavior : Behavior<Control>
{
	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.DoubleTappedEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DoubleTapped(TappedEventArgs e)
	{
		if (AssociatedObject is not { ContextFlyout: { } flyout } control)
		{
			return;
		}

		flyout.ShowAt(control);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?
			.GetObservable(InputElement.DoubleTappedEvent)
			.Subscribe(AssociatedObject_DoubleTapped)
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
