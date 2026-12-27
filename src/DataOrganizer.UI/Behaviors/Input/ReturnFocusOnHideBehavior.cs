using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Gives the keyboard focus that is lost with the hiding of the associated <see cref="InputElement" /> back to the element
/// of the same window that had it before.
/// </summary>
internal sealed class ReturnFocusOnHideBehavior : StyledElementBehavior<InputElement>
{
	#region Data
	/// <summary>
	/// Subscriptions to the associated element and its window while the element is in the visual tree.
	/// </summary>
	private readonly SerialDisposable _subscriptions = new();

	/// <summary>
	/// Element outside the associated one that had the focus last; held weakly, as it may close meanwhile.
	/// </summary>
	private WeakReference<IInputElement>? _previous;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.GotFocusEvent" /> handler of the window of
	/// <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void TopLevel_GotFocus(object? sender, FocusChangedEventArgs e)
	{
		if (e.Source is not IInputElement element
			|| element == AssociatedObject
			|| (element is ILogical logical && AssociatedObject?.IsLogicalAncestorOf(logical) == true))
		{
			return;
		}

		_previous = new(element);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttachedToVisualTree()
	{
		base.OnAttachedToVisualTree();

		if (AssociatedObject is not { } element || TopLevel.GetTopLevel(element) is not { } topLevel)
		{
			return;
		}

		// The window is followed rather than the element: the focus may come to the element straight from another window.
		_subscriptions.Disposable = new CompositeDisposable(
			topLevel.AddDisposableHandler(InputElement.GotFocusEvent, TopLevel_GotFocus, handledEventsToo: true),
			element
				.GetObservable(Visual.IsVisibleProperty)
				.Where(static x => !x)
				.Subscribe(_ => ReturnFocus()));
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		_subscriptions.Disposable = null;

		base.OnDetachedFromVisualTree();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the focus back unless it is elsewhere in the window already.
	/// </summary>
	private void ReturnFocus()
	{
		if (_previous is not { } reference
			|| !reference.TryGetTarget(out IInputElement? previous)
			|| TopLevel.GetTopLevel(AssociatedObject)?.FocusManager?.GetFocusedElement() is not null)
		{
			return;
		}

		previous.Focus();
	}
	#endregion
}
