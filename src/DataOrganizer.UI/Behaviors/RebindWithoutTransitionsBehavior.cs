using Avalonia;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Extensions.Views;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Turns off the transitions of the attached control while it takes another data context, so that a reused view shows
/// its new item at once instead of animating to it.
/// </summary>
internal sealed class RebindWithoutTransitionsBehavior : Behavior<Control>
{
	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="StyledElement.DataContextChanged" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DataContextChanged() => AssociatedObject?.SkipTransitions();
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		if (AssociatedObject is not { } control)
		{
			return;
		}

		Observable
			.FromEventPattern<EventHandler, EventArgs>(
				x => control.DataContextChanged += x,
				x => control.DataContextChanged -= x)
			.Subscribe(_ => AssociatedObject_DataContextChanged())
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
