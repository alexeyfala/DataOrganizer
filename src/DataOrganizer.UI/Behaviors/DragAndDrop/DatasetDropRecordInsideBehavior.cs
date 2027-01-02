using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Enums;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using System;
using System.Collections.ObjectModel;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Windows.Input;

namespace DataOrganizer.UI.Behaviors.DragAndDrop;

/// <summary>
/// Accepts a record dragged by <see cref="DatasetRecordDragBehavior" /> onto the associated element and hands its move to
/// <see cref="MoveCommand" />, drawing an insertion indicator while the pointer is over the target.
/// </summary>
internal sealed class DatasetDropRecordInsideBehavior : Behavior<Control>
{
	#region Properties
	/// <summary>
	/// Command that moves the dropped record, given a <see cref="DatasetRecordMove" />.
	/// </summary>
	public ICommand? MoveCommand
	{
		get => GetValue(MoveCommandProperty);
		set => SetValue(MoveCommandProperty, value);
	}

	/// <summary>
	/// Root record collection used to resolve the dragged record's owner.
	/// </summary>
	public ObservableCollection<DatasetRecordBase>? Records
	{
		get => GetValue(RecordsProperty);
		set => SetValue(RecordsProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="MoveCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> MoveCommandProperty = AvaloniaProperty
		.Register<DatasetDropRecordInsideBehavior, ICommand?>(name: nameof(MoveCommand));

	/// <summary>
	/// Identifies the <see cref="Records" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ObservableCollection<DatasetRecordBase>?> RecordsProperty = AvaloniaProperty
		.Register<DatasetDropRecordInsideBehavior, ObservableCollection<DatasetRecordBase>?>(name: nameof(Records));
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _subscriptions = [];

	/// <summary>
	/// Insertion indicator shown in the adorner layer while a valid drag is over the target.
	/// </summary>
	private Border? _adorner;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="DragDrop.DragLeaveEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DragLeave(DragEventArgs e) => RemoveAdorner();

	/// <summary>
	/// <see cref="DragDrop.DragOverEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DragOver(DragEventArgs e)
	{
		// A drag nobody handles counts as taken, so the element refuses all it does not take: foreign data and, in the
		// read-only mode, which disables the behavior, records too.
		if (!IsEnabled || !TryResolve(e, out _, out _, out DropPlacement placement))
		{
			e.DragEffects = DragDropEffects.None;

			RemoveAdorner();

			e.Handled = true;

			return;
		}

		e.DragEffects = DragDropEffects.Move;

		ShowAdorner(placement);

		e.Handled = true;
	}

	/// <summary>
	/// <see cref="DragDrop.DropEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_Drop(DragEventArgs e)
	{
		RemoveAdorner();

		// Refuses the same as the drag over the element, and a record of another dataset.
		if (!IsEnabled
			|| e.DataTransfer.TryGetValue(DatasetRecordDragBehavior.RecordFormat) is not { } drag
			|| !TryResolve(e, out ObservableCollection<DatasetRecordBase> target, out int index, out _)
			|| Records is null
			|| DatasetRecordTree.FindOwner(Records, drag.Record) is null)
		{
			e.DragEffects = DragDropEffects.None;

			e.Handled = true;

			return;
		}

		e.DragEffects = DragDropEffects.Move;

		e.Handled = true;

		drag.IsAccepted = true;

		MoveCommand?.Execute(new DatasetRecordMove
		{
			Index = index,
			Record = drag.Record,
			Target = target
		});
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

		DragDrop.SetAllowDrop(AssociatedObject, true);

		AssociatedObject
			.GetObservable(DragDrop.DragOverEvent)
			.Subscribe(AssociatedObject_DragOver)
			.DisposeWith(_subscriptions);

		AssociatedObject
			.GetObservable(DragDrop.DragLeaveEvent)
			.Subscribe(AssociatedObject_DragLeave)
			.DisposeWith(_subscriptions);

		AssociatedObject
			.GetObservable(DragDrop.DropEvent)
			.Subscribe(AssociatedObject_Drop)
			.DisposeWith(_subscriptions);
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		RemoveAdorner();

		// Clear, not Dispose: the next OnAttachedToVisualTree subscribes into the same _subscriptions.
		_subscriptions.Clear();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Removes the insertion indicator from the adorner layer.
	/// </summary>
	private void RemoveAdorner()
	{
		if (_adorner is null || AssociatedObject is null)
		{
			return;
		}

		AdornerLayer
			.GetAdornerLayer(AssociatedObject)?
			.Children
			.Remove(_adorner);

		_adorner = null;
	}

	/// <summary>
	/// Resolves the brush used to paint the insertion indicator.
	/// </summary>
	private IBrush ResolveIndicatorBrush()
	{
		return AssociatedObject?.TryFindResource("MaterialPrimaryMidBrush", out object? resource) == true
			&& resource is IBrush brush
			? brush
			: Brushes.DodgerBlue;
	}

	/// <summary>
	/// Shows the insertion indicator for <paramref name="placement" /> over the associated element.
	/// </summary>
	private void ShowAdorner(DropPlacement placement)
	{
		if (AssociatedObject is null
			|| AdornerLayer.GetAdornerLayer(AssociatedObject) is not { } layer)
		{
			return;
		}

		if (_adorner is null)
		{
			_adorner = new Border
			{
				BorderBrush = ResolveIndicatorBrush(),
				IsHitTestVisible = false
			};

			AdornerLayer.SetAdornedElement(_adorner, AssociatedObject);

			layer
				.Children
				.Add(_adorner);
		}

		_adorner.BorderThickness = placement switch
		{
			DropPlacement.Into => new Thickness(2.0),
			DropPlacement.After => new Thickness(0.0, 0.0, 0.0, 2.0),
			_ => new Thickness(0.0, 2.0, 0.0, 0.0)
		};

		_adorner.CornerRadius = placement == DropPlacement.Into
			? new CornerRadius(4.0)
			: default;
	}

	/// <summary>
	/// Resolves the drop target collection, insertion index and placement for the current pointer state.
	/// Returns <c>false</c> when the drag is foreign or the target is not allowed.
	/// </summary>
	private bool TryResolve(
		DragEventArgs e,
		out ObservableCollection<DatasetRecordBase> target,
		out int index,
		out DropPlacement placement)
	{
		target = null!;

		index = 0;

		placement = DropPlacement.Into;

		if (Records is null
			|| AssociatedObject is null
			|| e.DataTransfer.TryGetValue(DatasetRecordDragBehavior.RecordFormat) is not { } drag)
		{
			return false;
		}

		double pointerYRatio = AssociatedObject.Bounds.Height > 0.0
			? e.GetPosition(AssociatedObject).Y / AssociatedObject.Bounds.Height
			: 0.0;

		return DatasetRecordTree.TryResolveTarget(
			Records,
			drag.Record,
			AssociatedObject.DataContext as DatasetRecordBase,
			pointerYRatio,
			out target,
			out index,
			out placement);
	}
	#endregion
}
