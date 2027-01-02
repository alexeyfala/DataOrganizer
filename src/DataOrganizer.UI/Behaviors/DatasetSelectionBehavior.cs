using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.Documents.DatasetRecords.Models;
using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Selects the record whose row a press of the left or the right button falls on inside the associated list: the row of a
/// record or the header of a group.
/// </summary>
internal sealed class DatasetSelectionBehavior : StyledElementBehavior<Control>
{
	#region Properties
	/// <summary>
	/// The record pressed last.
	/// </summary>
	public DatasetRecordBase? SelectedRecord
	{
		get => GetValue(SelectedRecordProperty);
		set => SetValue(SelectedRecordProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the attached property that marks the row of a record, whose data a press inside it selects.
	/// </summary>
	public static readonly AttachedProperty<bool> IsRowProperty = AvaloniaProperty
		.RegisterAttached<DatasetSelectionBehavior, Control, bool>(name: "IsRow");

	/// <summary>
	/// Identifies the <see cref="SelectedRecord" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<DatasetRecordBase?> SelectedRecordProperty = AvaloniaProperty
		.Register<DatasetSelectionBehavior, DatasetRecordBase?>(name: nameof(SelectedRecord));
	#endregion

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
		PointerUpdateKind button = e
			.GetCurrentPoint(null)
			.Properties
			.PointerUpdateKind;

		if (button is not (PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.RightButtonPressed)
			|| e.Source is not Visual source)
		{
			return;
		}

		// A press outside every row, as between the records of a group or inside the note of a record, which reaches the
		// list through the logical tree, selects nothing.
		if (source
			.GetSelfAndVisualAncestors()
			.TakeWhile(x => x != AssociatedObject)
			.OfType<Control>()
			.FirstOrDefault(GetIsRow) is not { DataContext: DatasetRecordBase record })
		{
			return;
		}

		SelectedRecord = record;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Returns whether <paramref name="element" /> is the row of a record.
	/// </summary>
	public static bool GetIsRow(Control element) => element.GetValue(IsRowProperty);

	/// <summary>
	/// Marks <paramref name="element" /> as the row of a record, or takes the mark off.
	/// </summary>
	public static void SetIsRow(Control element, bool value) => element.SetValue(IsRowProperty, value);

	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		// Tunnel with handled events too: the buttons of a record and the header of a group take their presses.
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
