using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus that is lost with the hiding of the associated <see cref="InputElement" /> back to the element
/// it came from.
/// </summary>
internal sealed class ReturnFocusOnHideBehavior : StyledElementBehavior<InputElement>
{
	#region Data
	/// <summary>
	/// Subscriptions to the associated element while the behavior is attached.
	/// </summary>
	private readonly SerialDisposable _subscriptions = new();

	/// <summary>
	/// Element outside the associated one that had the focus last; held weakly, as it may close meanwhile.
	/// </summary>
	private WeakReference<IInputElement>? _previous;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.GotFocus" /> event handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_GotFocus(object? sender, FocusChangedEventArgs e)
	{
		// The focus comes from nowhere when the window is activated again, and from the inside also out of an own menu.
		if (e.OldFocusedElement is not { } previous
			|| (previous is ILogical logical && AssociatedObject?.IsLogicalAncestorOf(logical) == true))
		{
			return;
		}

		_previous = new(previous);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		if (AssociatedObject is not { } element)
		{
			return;
		}

		element.GotFocus += AssociatedObject_GotFocus;

		_subscriptions.Disposable = new CompositeDisposable(
			element
				.GetObservable(Visual.IsVisibleProperty)
				.Where(static x => !x)
				.Subscribe(_ => ReturnFocus()),
			Disposable.Create(() => element.GotFocus -= AssociatedObject_GotFocus));
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		_subscriptions.Disposable = null;

		base.OnDetaching();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the focus back unless it is elsewhere in the window already.
	/// </summary>
	private void ReturnFocus()
	{
		WeakReference<IInputElement>? reference = _previous;

		_previous = null;

		if (reference is null
			|| !reference.TryGetTarget(out IInputElement? previous)
			|| TopLevel.GetTopLevel(AssociatedObject)?.FocusManager?.GetFocusedElement() is not null)
		{
			return;
		}

		previous.Focus();
	}
	#endregion
}
