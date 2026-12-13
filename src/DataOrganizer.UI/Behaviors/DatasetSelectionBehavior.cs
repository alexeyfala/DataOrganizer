using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.Documents.DatasetRecords.Models;
using System.Linq;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Selects the record that a press of the left or the right button falls on inside the associated list: a field, a row,
/// the header or the frame of a group.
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
	/// Identifies the <see cref="SelectedRecord" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<DatasetRecordBase?> SelectedRecordProperty = AvaloniaProperty
		.Register<DatasetSelectionBehavior, DatasetRecordBase?>(name: nameof(SelectedRecord));
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.PointerPressedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_PointerPressed(
		object? sender,
		PointerPressedEventArgs e)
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

		// A press inside the note of a record reaches the list through the logical tree, but the visual tree of the note
		// holds no record, so it selects nothing.
		if (source
			.GetSelfAndVisualAncestors()
			.TakeWhile(x => x != AssociatedObject)
			.Select(static x => x.DataContext)
			.OfType<DatasetRecordBase>()
			.FirstOrDefault() is not
			{ } record)
		{
			return;
		}

		SelectedRecord = record;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		// Tunnel with handled events too: the buttons of a record and the header of a group take their presses.
		AssociatedObject?.AddHandler(
			InputElement.PointerPressedEvent,
			AssociatedObject_PointerPressed,
			RoutingStrategies.Tunnel,
			handledEventsToo: true);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		AssociatedObject?.RemoveHandler(
			InputElement.PointerPressedEvent,
			AssociatedObject_PointerPressed);
	}
	#endregion
}
