using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.DragAndDrop;

// Source code taken from:
// https://github.com/wieslawsoltes/Xaml.Behaviors/blob/master/src/Xaml.Behaviors.Interactions.Draggable/AutoScrollOnDragBehavior.cs

/// <summary>
/// Automatically scrolls the associated <see cref="ScrollViewer"/> when the pointer is dragged near its edges.
/// </summary>
internal sealed class AutoScrollOnDragBehavior : StyledElementBehavior<Visual>
{
	#region Properties
	/// <summary>
	/// Gets or sets the distance from the edge that triggers scrolling.
	/// </summary>
	public double EdgeDistance
	{
		get => GetValue(EdgeDistanceProperty);
		set => SetValue(EdgeDistanceProperty, value);
	}

	/// <summary>
	/// Gets or sets the amount scrolled when triggered.
	/// </summary>
	public double ScrollDelta
	{
		get => GetValue(ScrollDeltaProperty);
		set => SetValue(ScrollDeltaProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="EdgeDistance"/> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> EdgeDistanceProperty = AvaloniaProperty
		.Register<AutoScrollOnDragBehavior, double>(nameof(EdgeDistance), 20);

	/// <summary>
	/// Identifies the <see cref="ScrollDelta"/> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> ScrollDeltaProperty = AvaloniaProperty
		.Register<AutoScrollOnDragBehavior, double>(nameof(ScrollDelta), 10);
	#endregion

	#region Data
	/// <summary>
	/// Subscriptions to the scroll viewer inside <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private readonly CompositeDisposable _subscriptions = [];

	/// <summary>
	/// <c>True</c> when a drag is in progress.
	/// </summary>
	private bool _dragging;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerCaptureLostEvent" /> handler of <see cref="ScrollViewer" />.
	/// </summary>
	private void ScrollViewer_PointerCaptureLost(PointerCaptureLostEventArgs e)
	{
		_dragging = false;
	}

	/// <summary>
	/// <see cref="InputElement.PointerMovedEvent" /> handler of <see cref="ScrollViewer" />.
	/// </summary>
	private void ScrollViewer_PointerMoved(ScrollViewer scrollViewer, PointerEventArgs e)
	{
		if (!IsEnabled || !_dragging)
		{
			return;
		}

		Point position = e.GetPosition(scrollViewer);

		double newX = scrollViewer
			.Offset
			.X;

		double newY = scrollViewer
			.Offset
			.Y;

		if (position.X < EdgeDistance)
		{
			newX = Math.Max(newX - ScrollDelta, 0);
		}
		else if (position.X > scrollViewer.Bounds.Width - EdgeDistance)
		{
			newX = Math.Min(newX + ScrollDelta, Math.Max(scrollViewer.Extent.Width - scrollViewer.Bounds.Width, 0));
		}

		if (position.Y < EdgeDistance)
		{
			newY = Math.Max(newY - ScrollDelta, 0);
		}
		else if (position.Y > scrollViewer.Bounds.Height - EdgeDistance)
		{
			newY = Math.Min(newY + ScrollDelta, Math.Max(scrollViewer.Extent.Height - scrollViewer.Bounds.Height, 0));
		}

		if (Math.Abs(newX - scrollViewer.Offset.X) > double.Epsilon || Math.Abs(newY - scrollViewer.Offset.Y) > double.Epsilon)
		{
			scrollViewer.Offset = new Vector(newX, newY);
		}
	}

	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="ScrollViewer" />.
	/// </summary>
	private void ScrollViewer_PointerPressed(ScrollViewer scrollViewer, PointerPressedEventArgs e)
	{
		if (!IsEnabled || !e.GetCurrentPoint(scrollViewer).Properties.IsLeftButtonPressed)
		{
			return;
		}

		_dragging = true;
	}

	/// <summary>
	/// <see cref="InputElement.PointerReleasedEvent" /> handler of <see cref="ScrollViewer" />.
	/// </summary>
	private void ScrollViewer_PointerReleased(PointerReleasedEventArgs e)
	{
		if (e.InitialPressMouseButton != MouseButton.Left)
		{
			return;
		}

		_dragging = false;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		base.OnDetachedFromVisualTree();

		// Clear, not Dispose: the next OnLoaded subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}

	/// <inheritdoc />
	protected override void OnLoaded()
	{
		base.OnLoaded();

		if (AssociatedObject?.FindDescendantOfType<ScrollViewer>() is not { } scrollViewer)
		{
			return;
		}

		// The loss is raised directly on the element that held the capture and on each of its ancestors, never tunnelled.
		scrollViewer
			.GetObservable(InputElement.PointerCaptureLostEvent)
			.Subscribe(ScrollViewer_PointerCaptureLost)
			.DisposeWith(_subscriptions);

		scrollViewer
			.GetObservable(InputElement.PointerMovedEvent, RoutingStrategies.Tunnel)
			.Subscribe(x => ScrollViewer_PointerMoved(scrollViewer, x))
			.DisposeWith(_subscriptions);

		scrollViewer
			.GetObservable(InputElement.PointerPressedEvent, RoutingStrategies.Tunnel)
			.Subscribe(x => ScrollViewer_PointerPressed(scrollViewer, x))
			.DisposeWith(_subscriptions);

		scrollViewer
			.GetObservable(InputElement.PointerReleasedEvent, RoutingStrategies.Tunnel)
			.Subscribe(ScrollViewer_PointerReleased)
			.DisposeWith(_subscriptions);
	}
	#endregion
}
