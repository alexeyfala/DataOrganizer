using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Keeps the keys that move over the rows of a list or a tree, expand or collapse them from bubbling to an outer control.
/// </summary>
internal sealed class SuppressNavigationKeysBubblingBehavior : Behavior<Interactive>
{
	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_KeyDown(KeyEventArgs e)
	{
		if (!IsRowKey(e.Key))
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
			.GetObservable(InputElement.KeyDownEvent)
			.Subscribe(AssociatedObject_KeyDown)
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

	#region Helpers
	/// <summary>
	/// Returns <c>true</c> for a key that a list or a tree takes for its rows.
	/// </summary>
	private static bool IsRowKey(Key key)
	{
		return key is Key.Enter or Key.Add or Key.Subtract or Key.Multiply or Key.Divide
			|| key.ToNavigationDirection()?.IsDirectional() == true;
	}
	#endregion
}
