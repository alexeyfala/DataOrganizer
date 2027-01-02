using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Helpers.Views;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Selects the row of a list on a press of the left or the right button anywhere inside it: a button of the row takes its
/// press, and the list alone would leave the selection on another row.
/// </summary>
internal sealed class SelectRowOnPressBehavior : StyledElementBehavior<Control>
{
	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerPressed(PointerPressedEventArgs e)
	{
		// A press inside the popup of a note comes through the logical tree and changes nothing.
		if (AssociatedObject is not { } row
			|| e.Properties.PointerUpdateKind is not (PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.RightButtonPressed)
			|| !InputSourceHelper.IsFromVisualSubtree(row, e.Source))
		{
			return;
		}

		row
			.FindAncestorOfType<ListBox>()?
			.SetCurrentValue(SelectingItemsControl.SelectedItemProperty, row.DataContext);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?
			.GetObservable(
				InputElement.PointerPressedEvent,
				RoutingStrategies.Tunnel,
				handledEventsToo: true)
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
