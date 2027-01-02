using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Messages;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Interfaces;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Behaviors.DragAndDrop;

/// <summary>
/// Drags the text of the associated element into other applications with the mouse alone, and the record it shows, if one
/// is given, inside the editor for reordering; the drop location decides which is consumed.
/// </summary>
internal sealed class DatasetRecordDragBehavior : Behavior<Control>
{
	#region Properties
	/// <summary>
	/// Pointer travel in pixels required before a drag starts.
	/// </summary>
	public double DragThreshold
	{
		get => GetValue(DragThresholdProperty);
		set => SetValue(DragThresholdProperty, value);
	}

	/// <inheritdoc cref="ITaskExceptionHandler" />
	public ITaskExceptionHandler? ExceptionHandler
	{
		get => GetValue(ExceptionHandlerProperty);
		set => SetValue(ExceptionHandlerProperty, value);
	}

	/// <summary>
	/// Source of the value that the element hides; it is opened only when another application asks for the text.
	/// </summary>
	public IHiddenValueSource? HiddenValueSource
	{
		get => GetValue(HiddenValueSourceProperty);
		set => SetValue(HiddenValueSourceProperty, value);
	}

	/// <summary>
	/// Record carried by the drag operation for in-editor reordering; without one the text can only be copied.
	/// </summary>
	public DatasetRecordBase? Record
	{
		get => GetValue(RecordProperty);
		set => SetValue(RecordProperty, value);
	}

	/// <summary>
	/// Text carried by the drag operation for other applications.
	/// </summary>
	public string? Text
	{
		get => GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="DragThreshold" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> DragThresholdProperty = AvaloniaProperty
		.Register<DatasetRecordDragBehavior, double>(name: nameof(DragThreshold), 4.0);

	/// <summary>
	/// Identifies the <see cref="ExceptionHandler" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ITaskExceptionHandler?> ExceptionHandlerProperty = AvaloniaProperty
		.Register<DatasetRecordDragBehavior, ITaskExceptionHandler?>(name: nameof(ExceptionHandler));

	/// <summary>
	/// Identifies the <see cref="HiddenValueSource" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IHiddenValueSource?> HiddenValueSourceProperty = AvaloniaProperty
		.Register<DatasetRecordDragBehavior, IHiddenValueSource?>(name: nameof(HiddenValueSource));

	/// <summary>
	/// Identifies the <see cref="Record" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<DatasetRecordBase?> RecordProperty = AvaloniaProperty
		.Register<DatasetRecordDragBehavior, DatasetRecordBase?>(name: nameof(Record));

	/// <summary>
	/// Identifies the <see cref="Text" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty
		.Register<DatasetRecordDragBehavior, string?>(name: nameof(Text));
	#endregion

	#region Data
	/// <summary>
	/// Application-private format carrying the dragged record; never serialized to other processes.
	/// </summary>
	public static readonly DataFormat<DatasetRecordDrag> RecordFormat = DataFormat.CreateInProcessFormat<DatasetRecordDrag>("DataOrganizer.Dataset.RecordReorder");

	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];

	/// <summary>
	/// <c>True</c> once the drag operation has been started for the current press.
	/// </summary>
	private bool _dragStarted;

	/// <summary>
	/// <c>True</c> while the left button is held after a press on the associated element.
	/// </summary>
	private bool _pressed;

	/// <summary>
	/// Pointer position at press time, used to measure the drag threshold.
	/// </summary>
	private Point _start;

	/// <summary>
	/// Press event that seeds the drag operation.
	/// </summary>
	private PointerPressedEventArgs? _triggerEvent;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerCaptureLostEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerCaptureLost(PointerCaptureLostEventArgs e) => Reset();

	/// <summary>
	/// <see cref="InputElement.PointerMovedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerMoved(PointerEventArgs e)
	{
		if (!IsEnabled
			|| !_pressed
			|| _dragStarted
			|| AssociatedObject is null
			|| (Record is null && HiddenValueSource is null && string.IsNullOrWhiteSpace(Text))
			|| !e.GetCurrentPoint(AssociatedObject).Properties.IsLeftButtonPressed)
		{
			return;
		}

		Point diff = _start - e.GetPosition(AssociatedObject);

		if (Math.Abs(diff.X) < DragThreshold && Math.Abs(diff.Y) < DragThreshold)
		{
			return;
		}

		_dragStarted = true;

		Task drag = StartDragAsync();

		// Without a handler the drag still runs, only its failure goes unobserved.
		ExceptionHandler?.Watch(drag);
	}

	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerPressed(PointerPressedEventArgs e)
	{
		if (!IsEnabled
			|| AssociatedObject is null
			|| !InputSourceHelper.IsFromVisualSubtree(AssociatedObject, e.Source)
			|| !e.GetCurrentPoint(AssociatedObject).Properties.IsLeftButtonPressed)
		{
			return;
		}

		_pressed = true;

		_dragStarted = false;

		_start = e.GetPosition(AssociatedObject);

		_triggerEvent = e;
	}

	/// <summary>
	/// <see cref="InputElement.PointerReleasedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerReleased(PointerReleasedEventArgs e) => Reset();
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
		AssociatedObject
			.GetObservable(InputElement.PointerCaptureLostEvent)
			.Subscribe(AssociatedObject_PointerCaptureLost)
			.DisposeWith(_subscriptions);

		AssociatedObject
			.GetObservable(InputElement.PointerMovedEvent, RoutingStrategies.Tunnel)
			.Subscribe(AssociatedObject_PointerMoved)
			.DisposeWith(_subscriptions);

		// handledEventsToo: an ancestor (e.g. the group Expander header) may mark the tunneled
		// press as handled before it reaches this element; the gesture must still observe it.
		AssociatedObject
			.GetObservable(
				InputElement.PointerPressedEvent,
				RoutingStrategies.Tunnel,
				handledEventsToo: true)
			.Subscribe(AssociatedObject_PointerPressed)
			.DisposeWith(_subscriptions);

		AssociatedObject
			.GetObservable(InputElement.PointerReleasedEvent, RoutingStrategies.Tunnel)
			.Subscribe(AssociatedObject_PointerReleased)
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		// Clear, not Dispose: the next OnAttachedToVisualTree subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds the drag payload: <paramref name="drag" /> for in-editor reordering and a plain text for other applications, which
	/// <paramref name="giveHiddenText" />, if there is one, gives out when it is asked for.
	/// </summary>
	private DataTransfer? CreateDataTransfer(DatasetRecordDrag? drag, Func<string>? giveHiddenText)
	{
		DataTransferItem? item = null;

		if (giveHiddenText is not null)
		{
			item = DataTransferItem.Create(DataFormat.Text, giveHiddenText);
		}
		else if (!string.IsNullOrWhiteSpace(Text))
		{
			item = DataTransferItem.CreateText(Text);
		}

		if (drag is not null)
		{
			if (item is null)
			{
				item = DataTransferItem.Create(RecordFormat, drag);
			}
			else
			{
				item.Set(RecordFormat, drag);
			}
		}

		if (item is null)
		{
			return null;
		}

		DataTransfer data = new();

		data.Add(item);

		return data;
	}

	/// <summary>
	/// Clears the pending drag-gesture state.
	/// </summary>
	private void Reset()
	{
		_pressed = false;

		_dragStarted = false;

		_triggerEvent = null;
	}

	/// <summary>
	/// Runs the drag-and-drop operation, offering a copy (text) and, with a record, a move (reorder).
	/// </summary>
	private async Task StartDragAsync()
	{
		if (_triggerEvent is not { } triggerEvent)
		{
			return;
		}

		object? shown = AssociatedObject?.DataContext;

		DatasetRecordDrag? drag = Record is { } record
			? new DatasetRecordDrag
			{
				Record = record
			}
			: null;

		using IStoredHiddenValue? hiddenValue = HiddenValueSource is { } source
			? await source.PrepareAsync(shown).ConfigureAwait(true)
			: null;

		// A button released while the value was read has ended the gesture, and a new press starts a drag of its own.
		if (!ReferenceEquals(_triggerEvent, triggerEvent))
		{
			return;
		}

		// A hidden value refused once it is asked for gives an empty text, and such a drag must not pulse.
		bool isTextGiven = hiddenValue is null;

		string GiveHiddenText()
		{
			string text = hiddenValue?.Open() ?? string.Empty;

			isTextGiven = text.Length > 0;

			return text;
		}

		using DataTransfer? data = CreateDataTransfer(drag, hiddenValue is null ? null : GiveHiddenText);

		if (data is null)
		{
			return;
		}

		DragDropEffects allowed = drag is null
			? DragDropEffects.Copy
			: DragDropEffects.Copy | DragDropEffects.Move;

		try
		{
			DragDropEffects result = await DragDrop
				.DoDragDropAsync(triggerEvent, data, allowed)
				.ConfigureAwait(true);

			// Other programs answer a taken text with a copy or a move, so only the mark tells a move inside the editor.
			// A list scrolled during the drag may have reused the element for another record, which must not pulse.
			if (result != DragDropEffects.None
				&& isTextGiven
				&& drag is not { IsAccepted: true }
				&& ReferenceEquals(AssociatedObject?.DataContext, shown))
			{
				(AssociatedObject as IHighlightable)?.PulseHighlight();
			}
		}
		finally
		{
			Reset();

			WeakReferenceMessenger
				.Default
				.Send(new DatasetRecordDragEndedMessage());
		}
	}
	#endregion
}
