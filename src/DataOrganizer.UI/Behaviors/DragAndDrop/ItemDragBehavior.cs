using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media.Transformation;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Hierarchy.FilteredLists.Dto;
using DataOrganizer.UI.Helpers.Views;
using System;

namespace DataOrganizer.UI.Behaviors.DragAndDrop;

// Source code taken from:
// https://github.com/wieslawsoltes/Xaml.Behaviors/blob/master/src/Xaml.Behaviors.Interactions.Draggable/ItemDragBehavior.cs

/// <summary>
/// Allows dragging items within an <see cref="ItemsControl"/>.
/// </summary>
internal sealed class ItemDragBehavior : Behavior<Control>
{
	#region Properties
	/// <summary>
	/// Gets or sets the horizontal drag threshold in pixels.
	/// </summary>
	public double HorizontalDragThreshold
	{
		get => GetValue(HorizontalDragThresholdProperty);
		set => SetValue(HorizontalDragThresholdProperty, value);
	}

	/// <summary>
	/// Command to detect when the item has dragged.
	/// </summary>
	public IRelayCommand? ItemDraggedCommand
	{
		get => GetValue(ItemDraggedCommandProperty);
		set => SetValue(ItemDraggedCommandProperty, value);
	}

	/// <summary>
	/// Gets or sets the orientation of the drag operation.
	/// </summary>
	public Orientation Orientation
	{
		get => GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>
	/// Gets or sets the vertical drag threshold in pixels.
	/// </summary>
	public double VerticalDragThreshold
	{
		get => GetValue(VerticalDragThresholdProperty);
		set => SetValue(VerticalDragThresholdProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="HorizontalDragThreshold"/> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> HorizontalDragThresholdProperty = AvaloniaProperty
		.Register<ItemDragBehavior, double>(name: nameof(HorizontalDragThreshold), 3);

	/// <summary>
	/// Identifies the <see cref="ItemDraggedCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IRelayCommand?> ItemDraggedCommandProperty = AvaloniaProperty
		.Register<ItemDragBehavior, IRelayCommand?>(name: nameof(ItemDraggedCommand));

	/// <summary>
	/// Identifies the <see cref="Orientation"/> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Orientation> OrientationProperty = AvaloniaProperty
		.Register<ItemDragBehavior, Orientation>(name: nameof(Orientation));

	/// <summary>
	/// Identifies the <see cref="VerticalDragThreshold"/> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> VerticalDragThresholdProperty = AvaloniaProperty
		.Register<ItemDragBehavior, double>(name: nameof(VerticalDragThreshold), 3);
	#endregion

	#region Data
	/// <summary>
	/// <c>True</c> while the pointer is captured for the drag.
	/// </summary>
	private bool _captured;

	/// <summary>
	/// Container of the dragged item.
	/// </summary>
	private Control? _draggedContainer;

	/// <summary>
	/// Index of the dragged item.
	/// </summary>
	private int _draggedIndex;

	/// <summary>
	/// <c>True</c> once the pointer has moved past the drag threshold.
	/// </summary>
	private bool _dragStarted;

	/// <summary>
	/// <c>True</c> from the press of the left button until the drag ends.
	/// </summary>
	private bool _enableDrag;

	/// <summary>
	/// Items control whose item is dragged.
	/// </summary>
	private ItemsControl? _itemsControl;

	/// <summary>
	/// Point where the left button was pressed.
	/// </summary>
	private Point _start;

	/// <summary>
	/// Index where the dragged item would be dropped.
	/// </summary>
	private int _targetIndex;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerCaptureLostEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerCaptureLost(
		object? sender,
		PointerCaptureLostEventArgs e)
	{
		Released();

		_captured = false;
	}

	/// <summary>
	/// <see cref="InputElement.PointerMovedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerMoved(
		object? sender,
		PointerEventArgs e)
	{
		PointerPointProperties properties = e
			.GetCurrentPoint(AssociatedObject)
			.Properties;

		if (!IsEnabled
			|| !_captured
			|| !properties.IsLeftButtonPressed
			|| _itemsControl?.Items is not { } items
			|| _draggedContainer?.RenderTransform is null
			|| !_enableDrag)
		{
			return;
		}

		Point position = e.GetPosition(_itemsControl);

		if (!_dragStarted && !HasPassedThreshold(position))
		{
			return;
		}

		_dragStarted = true;

		double delta = GetCoordinate(position) - GetCoordinate(_start);

		Translate(_draggedContainer, delta);

		_draggedIndex = _itemsControl.IndexFromContainer(_draggedContainer);

		_targetIndex = -1;

		for (int i = 0; i < items.Count; i++)
		{
			if (_itemsControl.ContainerFromIndex(i) is not { RenderTransform: not null } neighbour
				|| ReferenceEquals(neighbour, _draggedContainer))
			{
				continue;
			}

			ShiftNeighbour(
				_itemsControl,
				neighbour,
				_draggedContainer.Bounds,
				delta);
		}
	}

	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerPressed(
		object? sender,
		PointerPressedEventArgs e)
	{
		PointerPointProperties properties = e
			.GetCurrentPoint(AssociatedObject)
			.Properties;

		// A press inside a popup of the row, whose events pass through the row, drags nothing.
		if (!IsEnabled
			|| !properties.IsLeftButtonPressed
			|| AssociatedObject?.Parent is not ItemsControl itemsControl
			|| !InputSourceHelper.IsFromVisualSubtree(AssociatedObject, e.Source))
		{
			return;
		}

		_enableDrag = true;

		_dragStarted = false;

		_start = e.GetPosition(itemsControl);

		_draggedIndex = -1;

		_targetIndex = -1;

		_itemsControl = itemsControl;

		_draggedContainer = AssociatedObject;

		if (AssociatedObject is not null)
		{
			SetDraggingPseudoClasses(AssociatedObject, true);
		}

		ApplyTransforms(_itemsControl);

		_captured = true;
	}

	/// <summary>
	/// <see cref="InputElement.PointerReleasedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerReleased(
		object? sender,
		PointerReleasedEventArgs e)
	{
		if (!_captured)
		{
			return;
		}

		if (e.InitialPressMouseButton == MouseButton.Left)
		{
			Released();
		}

		_captured = false;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttachedToVisualTree()
	{
		if (AssociatedObject is null)
		{
			return;
		}

		// The loss is raised directly on the element that held the capture and on each of its ancestors, never tunnelled.
		AssociatedObject.AddHandler(
			InputElement.PointerCaptureLostEvent,
			AssociatedObject_PointerCaptureLost);

		AssociatedObject.AddHandler(
			InputElement.PointerMovedEvent,
			AssociatedObject_PointerMoved,
			RoutingStrategies.Tunnel);

		AssociatedObject.AddHandler(
			InputElement.PointerPressedEvent,
			AssociatedObject_PointerPressed,
			RoutingStrategies.Tunnel);

		AssociatedObject.AddHandler(
			InputElement.PointerReleasedEvent,
			AssociatedObject_PointerReleased,
			RoutingStrategies.Tunnel);
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		if (AssociatedObject is null)
		{
			return;
		}

		AssociatedObject.RemoveHandler(
			InputElement.PointerCaptureLostEvent,
			AssociatedObject_PointerCaptureLost);

		AssociatedObject.RemoveHandler(
			InputElement.PointerMovedEvent,
			AssociatedObject_PointerMoved);

		AssociatedObject.RemoveHandler(
			InputElement.PointerPressedEvent,
			AssociatedObject_PointerPressed);

		AssociatedObject.RemoveHandler(
			InputElement.PointerReleasedEvent,
			AssociatedObject_PointerReleased);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves every item container back to its place.
	/// </summary>
	private static void ApplyTransforms(ItemsControl? itemsControl)
	{
		if (itemsControl?.Items is not { } items)
		{
			return;
		}

		for (int i = 0; i < items.Count; i++)
		{
			if (itemsControl.ContainerFromIndex(i) is { } control)
			{
				SetTranslateTransform(
					control,
					0.0,
					0.0);
			}
		}
	}

	/// <summary>
	/// Sets or clears the <c>:dragging</c> pseudo-class of the control.
	/// </summary>
	private static void SetDraggingPseudoClasses(Control control, bool isDragging)
	{
		if (isDragging)
		{
			((IPseudoClasses)control.Classes).Add(":dragging");
		}
		else
		{
			((IPseudoClasses)control.Classes).Remove(":dragging");
		}
	}

	/// <summary>
	/// Shifts the rendered control by the given offset.
	/// </summary>
	private static void SetTranslateTransform(
		Control control,
		double x,
		double y)
	{
		TransformOperations.Builder builder = new(1);

		builder.AppendTranslate(x, y);

		control.RenderTransform = builder.Build();
	}

	/// <summary>
	/// Coordinate of <paramref name="point" /> along <see cref="Orientation" />.
	/// </summary>
	private double GetCoordinate(Point point) => Orientation == Orientation.Horizontal ? point.X : point.Y;

	/// <summary>
	/// Length of <paramref name="bounds" /> along <see cref="Orientation" />.
	/// </summary>
	private double GetLength(Rect bounds) => Orientation == Orientation.Horizontal ? bounds.Width : bounds.Height;

	/// <summary>
	/// Start of <paramref name="bounds" /> along <see cref="Orientation" />.
	/// </summary>
	private double GetStart(Rect bounds) => Orientation == Orientation.Horizontal ? bounds.X : bounds.Y;

	/// <summary>
	/// <c>True</c> when the pointer at <paramref name="position" /> has moved from the press past the threshold of
	/// <see cref="Orientation" />.
	/// </summary>
	private bool HasPassedThreshold(Point position)
	{
		Point diff = _start - position;

		return Orientation == Orientation.Horizontal
			? Math.Abs(diff.X) > HorizontalDragThreshold
			: Math.Abs(diff.Y) > VerticalDragThreshold;
	}

	/// <summary>
	/// Ends the drag: puts the items back in place and reports the move of the dragged item.
	/// </summary>
	private void Released()
	{
		if (!_enableDrag)
		{
			return;
		}

		ApplyTransforms(_itemsControl);

		if (_itemsControl is not null)
		{
			foreach (Control control in _itemsControl.GetRealizedContainers())
			{
				SetDraggingPseudoClasses(control, true);
			}
		}

		if (_dragStarted)
		{
			if (_draggedIndex >= 0 && _targetIndex >= 0 && _draggedIndex != _targetIndex)
			{
				ItemDraggedCommand?.Execute(new IndexMove
				{
					DraggedIndex = _draggedIndex,
					TargetIndex = _targetIndex
				});
			}
		}

		if (_itemsControl is not null)
		{
			foreach (Control control in _itemsControl.GetRealizedContainers())
			{
				SetDraggingPseudoClasses(control, false);
			}
		}

		if (_draggedContainer is not null)
		{
			SetDraggingPseudoClasses(_draggedContainer, false);
		}

		_draggedIndex = -1;

		_targetIndex = -1;

		_enableDrag = false;

		_dragStarted = false;

		_itemsControl = null;

		_draggedContainer = null;
	}

	/// <summary>
	/// Moves <paramref name="neighbour" /> aside once the dragged item has passed its middle, else back to its place, and
	/// keeps the index where the dragged item would land.
	/// </summary>
	private void ShiftNeighbour(
		ItemsControl itemsControl,
		Control neighbour,
		Rect draggedBounds,
		double delta)
	{
		double draggedStart = GetStart(draggedBounds);

		double draggedLength = GetLength(draggedBounds);

		double neighbourStart = GetStart(neighbour.Bounds);

		double neighbourMiddle = neighbourStart + (GetLength(neighbour.Bounds) / 2.0);

		int index = itemsControl.IndexFromContainer(neighbour);

		if (neighbourStart > draggedStart && draggedStart + delta + draggedLength >= neighbourMiddle)
		{
			Translate(neighbour, -draggedLength);

			_targetIndex = Math.Max(_targetIndex, index);
		}
		else if (neighbourStart < draggedStart && draggedStart + delta <= neighbourMiddle)
		{
			Translate(neighbour, draggedLength);

			_targetIndex = _targetIndex == -1 ? index : Math.Min(_targetIndex, index);
		}
		else
		{
			Translate(neighbour, 0.0);
		}
	}

	/// <summary>
	/// Shifts the rendered <paramref name="control" /> by <paramref name="offset" /> along <see cref="Orientation" />.
	/// </summary>
	private void Translate(Control control, double offset)
	{
		bool isHorizontal = Orientation == Orientation.Horizontal;

		SetTranslateTransform(
			control,
			isHorizontal ? offset : 0.0,
			isHorizontal ? 0.0 : offset);
	}
	#endregion
}
