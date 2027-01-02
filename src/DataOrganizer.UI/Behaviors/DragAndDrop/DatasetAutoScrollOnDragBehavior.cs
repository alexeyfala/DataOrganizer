using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.DatasetRecords.Messages;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors.DragAndDrop;

/// <summary>
/// Scrolls the associated <see cref="ScrollViewer" /> vertically while a record drag hovers near its
/// top or bottom edge, so distant drop targets can be reached during the drag.
/// </summary>
internal sealed class DatasetAutoScrollOnDragBehavior : StyledElementBehavior<ScrollViewer>, IRecipient<DatasetRecordDragEndedMessage>
{
	#region Properties
	/// <summary>
	/// Distance from the edge that triggers scrolling.
	/// </summary>
	public double EdgeDistance
	{
		get => GetValue(EdgeDistanceProperty);
		set => SetValue(EdgeDistanceProperty, value);
	}

	/// <summary>
	/// Maximum pixels scrolled per timer tick, reached at full edge proximity.
	/// </summary>
	public double ScrollDelta
	{
		get => GetValue(ScrollDeltaProperty);
		set => SetValue(ScrollDeltaProperty, value);
	}

	/// <summary>
	/// Runs a tick at an interval until the tick returns <c>false</c>, <see cref="DispatcherTimer.Run" /> by default;
	/// disposing the result stops it.
	/// </summary>
	internal Func<Func<bool>, TimeSpan, IDisposable> RunTimer { get; init; } =
		static (tick, interval) => DispatcherTimer.Run(tick, interval);
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="EdgeDistance" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> EdgeDistanceProperty = AvaloniaProperty
		.Register<DatasetAutoScrollOnDragBehavior, double>(name: nameof(EdgeDistance), 24.0);

	/// <summary>
	/// Identifies the <see cref="ScrollDelta" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> ScrollDeltaProperty = AvaloniaProperty
		.Register<DatasetAutoScrollOnDragBehavior, double>(name: nameof(ScrollDelta), 36.0);
	#endregion

	#region Data
	/// <summary>
	/// Slowest speed factor, applied at the inner boundary of the edge zone so scrolling still creeps.
	/// </summary>
	private const double MinSpeedFactor = 0.12;

	/// <summary>
	/// Poll interval driving the continuous edge scroll.
	/// </summary>
	private static readonly TimeSpan ScrollInterval = TimeSpan.FromMilliseconds(30.0);

	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];

	/// <summary>
	/// <c>True</c> once the pointer of the current drag has been away from the edges; a drag that starts at an edge
	/// does not scroll before.
	/// </summary>
	private bool _canScroll;

	/// <summary>
	/// Current scroll direction: <c>-1</c> up, <c>1</c> down, <c>0</c> idle.
	/// </summary>
	private int _direction;

	/// <summary>
	/// Edge-proximity factor in the range 0..1 scaling the per-tick step.
	/// </summary>
	private double _intensity;

	/// <summary>
	/// <c>True</c> while the self-stopping scroll poll is running.
	/// </summary>
	private bool _scrolling;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="DragDrop.DragOverEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DragOver(DragEventArgs e)
	{
		if (!IsEnabled
			|| AssociatedObject is null
			|| e.DataTransfer.TryGetValue(DatasetRecordDragBehavior.RecordFormat) is null)
		{
			_direction = 0;

			return;
		}

		double y = e
			.GetPosition(AssociatedObject)
			.Y;

		double height = AssociatedObject
			.Bounds
			.Height;

		double maxY = Math.Max(AssociatedObject.Extent.Height - height, 0.0);

		bool isAtTop = y < EdgeDistance;

		bool isAtBottom = y > height - EdgeDistance;

		// A drag that starts at an edge, as a drag of the record at the top does, scrolls only once the pointer has left it.
		if (!isAtTop && !isAtBottom)
		{
			_canScroll = true;
		}

		// Arm an upward/downward direction only while there is room to scroll that way.
		if (_canScroll && isAtTop && AssociatedObject.Offset.Y > 0.0)
		{
			_direction = -1;

			_intensity = Math.Clamp((EdgeDistance - y) / EdgeDistance, 0.0, 1.0);
		}
		else if (_canScroll && isAtBottom && AssociatedObject.Offset.Y < maxY)
		{
			_direction = 1;

			_intensity = Math.Clamp((y - (height - EdgeDistance)) / EdgeDistance, 0.0, 1.0);
		}
		else
		{
			// Outside the edge zone, or at the edge the drag started at: let the drop targets decide the cursor and stop
			// scrolling.
			_direction = 0;

			return;
		}

		// Keep the cursor in the allowed state over edge gaps that host no drop target.
		e.DragEffects = DragDropEffects.Move;

		e.Handled = true;

		// Start the self-stopping poll once; further DragOver events only update the direction.
		if (!_scrolling)
		{
			_scrolling = true;

			_ = RunTimer(Poll, ScrollInterval);
		}
	}
	#endregion

	#region Methods
	/// <summary>
	/// Stops the scroll when a record drag ends.
	/// </summary>
	public void Receive(DatasetRecordDragEndedMessage message)
	{
		// The poll loop stops itself on its next tick once the direction is cleared.
		_direction = 0;

		_canScroll = false;
	}

	/// <inheritdoc />
	protected override void OnAttachedToVisualTree()
	{
		// handledEventsToo: record rows mark the drag-over as handled; the edge scroll still needs it.
		AssociatedObject?
			.GetObservable(DragDrop.DragOverEvent, handledEventsToo: true)
			.Subscribe(AssociatedObject_DragOver)
			.DisposeWith(_subscriptions);

		WeakReferenceMessenger
			.Default
			.RegisterAll(this);
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Clear the direction so any running poll ends itself on its next tick.
		_direction = 0;

		_canScroll = false;

		// Clear, not Dispose: the next OnAttachedToVisualTree subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Applies one proximity-scaled scroll step; returns <c>false</c> to end the poll loop
	/// once scrolling is no longer warranted.
	/// </summary>
	private bool Poll()
	{
		if (AssociatedObject is null || _direction == 0)
		{
			_scrolling = false;

			return false;
		}

		double offsetY = AssociatedObject
			.Offset
			.Y;

		double maxY = Math.Max(AssociatedObject.Extent.Height - AssociatedObject.Bounds.Height, 0.0);

		double factor = MinSpeedFactor + ((1.0 - MinSpeedFactor) * _intensity * _intensity);

		double step = ScrollDelta * factor * _direction;

		double newY = Math.Clamp(offsetY + step, 0.0, maxY);

		if (Math.Abs(newY - offsetY) > double.Epsilon)
		{
			AssociatedObject.Offset = new Vector(AssociatedObject.Offset.X, newY);
		}

		return true;
	}
	#endregion
}
