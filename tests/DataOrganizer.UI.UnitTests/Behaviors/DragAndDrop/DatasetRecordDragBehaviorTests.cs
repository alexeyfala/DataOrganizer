using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Messages;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.DragAndDrop;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Interfaces;
using DataOrganizer.UI.UnitTests.TestHelpers;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace DataOrganizer.UI.UnitTests.Behaviors.DragAndDrop;

/// <summary>
/// Tests of <see cref="DatasetRecordDragBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetRecordDragBehaviorTests
{
	#region Data
	/// <summary>
	/// Height of the dragged element and of the drop target.
	/// </summary>
	private const double ElementHeight = 40.0;

	/// <summary>
	/// Width of the dragged element and of the drop target.
	/// </summary>
	private const double ElementWidth = 100.0;

	/// <summary>
	/// A move far enough to start a drag at the default threshold.
	/// </summary>
	private static readonly Vector Far = new(10.0, 0.0);

	/// <summary>
	/// A point over the drop target, which lies below the dragged element.
	/// </summary>
	private static readonly Point OverTarget = new(50.0, ElementHeight + 20.0);

	/// <summary>
	/// A point over the dragged element where the press happens.
	/// </summary>
	private static readonly Point Start = new(10.0, 10.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.DragThreshold" />: a move shorter than the threshold in both directions starts
	/// no drag.
	/// </summary>
	[AvaloniaTest]
	public void DragThreshold_Keeps_A_Shorter_Move_From_Dragging([Values(4.0, 10.0)] double threshold, [Values] bool isVertical)
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			DragThreshold = threshold,
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		Point end = Start + (isVertical
			? new Vector(0.0, threshold - 1.0)
			: new Vector(threshold - 1.0, 0.0));

		// Act
		window.DragAndDrop(Start, end);

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.DragThreshold" />: a move as long as the threshold in either direction starts
	/// the drag.
	/// </summary>
	[AvaloniaTest]
	public void DragThreshold_Starts_The_Drag_At_Its_Distance([Values(4.0, 10.0)] double threshold, [Values] bool isVertical)
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			DragThreshold = threshold,
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		Point end = Start + (isVertical
			? new Vector(0.0, threshold)
			: new Vector(threshold, 0.0));

		// Act
		window.DragAndDrop(Start, end);

		// Assert
		drags
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.HiddenValueSource" />: a value refused only once its text is asked for gives an empty
	/// text, and the element does not pulse, though the drop is taken.
	/// </summary>
	[AvaloniaTest]
	public void HiddenValueSource_Gives_An_Empty_Text_Without_A_Pulse_For_A_Value_Refused_Later()
	{
		// Arrange
		string? droppedText = null;

		IHiddenValueSource source = Substitute.For<IHiddenValueSource>();

		IStoredHiddenValue hiddenValue = Substitute.For<IStoredHiddenValue>();

		// NSubstitute would answer with an empty text.
		hiddenValue
			.Open()
			.Returns((string?)null);

		source
			.PrepareAsync(Arg.Any<object?>())
			.Returns(hiddenValue);

		HighlightableBorder element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) =>
		{
			droppedText = e
				.DataTransfer
				.TryGetText();

			e.DragEffects = DragDropEffects.Copy;
		});

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			HiddenValueSource = source
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		droppedText
			.Should()
			.BeEmpty();

		element.Pulses
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.HiddenValueSource" />: a drag dropped nowhere does not open the value and forgets it.
	/// </summary>
	[AvaloniaTest]
	public void HiddenValueSource_Keeps_The_Value_Closed_Through_A_Cancelled_Drag()
	{
		// Arrange
		IHiddenValueSource source = Substitute.For<IHiddenValueSource>();

		IStoredHiddenValue hiddenValue = Substitute.For<IStoredHiddenValue>();

		source
			.PrepareAsync(Arg.Any<object?>())
			.Returns(hiddenValue);

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			HiddenValueSource = source
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		// Act
		window.DragAndDrop(Start, Start + Far);

		// Assert
		drags
			.Should()
			.ContainSingle();

		hiddenValue
			.DidNotReceive()
			.Open();

		hiddenValue
			.Received(1)
			.Dispose();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.HiddenValueSource" />: the value of the row is opened only when the drop place asks
	/// for the text, can only be copied, pulses the element and is forgotten with the end of the drag.
	/// </summary>
	[AvaloniaTest]
	public void HiddenValueSource_Opens_The_Value_When_Its_Text_Is_Asked_For()
	{
		// Arrange
		string text = RandomString.Create(10);

		object row = new();

		int openedBefore = -1;

		DragDropEffects offered = DragDropEffects.None;

		string? droppedText = null;

		IHiddenValueSource source = Substitute.For<IHiddenValueSource>();

		IStoredHiddenValue hiddenValue = Substitute.For<IStoredHiddenValue>();

		hiddenValue
			.Open()
			.Returns(text);

		source
			.PrepareAsync(row)
			.Returns(hiddenValue);

		HighlightableBorder element = new()
		{
			Background = Brushes.Transparent,
			DataContext = row,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) =>
		{
			openedBefore = hiddenValue
				.ReceivedCalls()
				.Count();

			offered = e.DragEffects;

			droppedText = e
				.DataTransfer
				.TryGetText();
		});

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			HiddenValueSource = source
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		openedBefore
			.Should()
			.Be(0);

		offered
			.Should()
			.Be(DragDropEffects.Copy);

		droppedText
			.Should()
			.Be(text);

		element.Pulses
			.Should()
			.Be(1);

		hiddenValue
			.Received(1)
			.Dispose();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.HiddenValueSource" />: a value read only after the button was released starts no drag,
	/// even when the button is pressed anew.
	/// </summary>
	[AvaloniaTest]
	public void HiddenValueSource_Starts_No_Drag_After_The_Release([Values] bool isPressedAgain)
	{
		// Arrange
		TaskCompletionSource<IStoredHiddenValue?> read = new();

		IHiddenValueSource source = Substitute.For<IHiddenValueSource>();

		IStoredHiddenValue hiddenValue = Substitute.For<IStoredHiddenValue>();

		source
			.PrepareAsync(Arg.Any<object?>())
			.Returns(read.Task);

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			HiddenValueSource = source
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.Drag(Start, Start + Far);

		if (isPressedAgain)
		{
			window.MouseDown(Start, MouseButton.Left);
		}

		// Act
		read.SetResult(hiddenValue);

		Dispatcher
			.UIThread
			.RunJobs();

		// Ends a drag that has started.
		window.MouseUp(Start, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();

		hiddenValue
			.Received(1)
			.Dispose();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.HiddenValueSource" />: a refused value starts no drag and is not asked for again while
	/// the button is held.
	/// </summary>
	[AvaloniaTest]
	public async Task HiddenValueSource_Starts_No_Drag_For_A_Refused_Value()
	{
		// Arrange
		IHiddenValueSource source = Substitute.For<IHiddenValueSource>();

		// NSubstitute would answer with a value.
		source
			.PrepareAsync(Arg.Any<object?>())
			.Returns((IStoredHiddenValue?)null);

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			HiddenValueSource = source
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		// Act
		window.DragAndDrop(Start, Start + Far);

		// Assert
		drags
			.Should()
			.BeEmpty();

		await source
			.Received(1)
			.PrepareAsync(Arg.Any<object?>());
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a behavior turned off after the press starts no drag on the move.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Off_Keeps_The_Move_From_Dragging()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.MouseDown(Start, MouseButton.Left);

		sut.IsEnabled = false;

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		window.MouseUp(Start + Far, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="StyledElementBehavior.IsEnabled" />: a press on a behavior turned off starts no drag, even when the
	/// behavior is turned on before the move.
	/// </summary>
	[AvaloniaTest]
	public void IsEnabled_Off_Keeps_The_Press_From_Dragging()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			IsEnabled = false,
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.MouseDown(Start, MouseButton.Left);

		sut.IsEnabled = true;

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		window.MouseUp(Start + Far, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a press whose capture is lost, as to another window or a popup, ends the
	/// gesture, so a later move with the button held starts no drag.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Capture_Lost_Ends_The_Gesture()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		Interaction
			.GetBehaviors(element)
			.Add(new DatasetRecordDragBehavior
			{
				Record = new ValueRecord()
			});

		Window window = HeadlessWindow.Show(element);

		IPointer? pointer = null;

		window.AddHandler(
			InputElement.PointerPressedEvent,
			(_, e) => pointer = e.Pointer,
			RoutingStrategies.Tunnel);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.MouseDown(Start, MouseButton.Left);

		pointer!.Capture(null);

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		// A drag that has started ends with the release.
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		window.MouseUp(Start + Far, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: the drag carries the record and its text in one item and offers a copy
	/// and a move.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Carries_The_Record_And_Its_Text_In_One_Item()
	{
		// Arrange
		ValueRecord record = new();

		string text = RandomString.Create(10);

		int itemCount = 0;

		DragDropEffects offered = DragDropEffects.None;

		DatasetRecordDrag? drag = null;

		string? droppedText = null;

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) =>
		{
			itemCount = e
				.DataTransfer
				.Items
				.Count;

			offered = e.DragEffects;

			drag = e
				.DataTransfer
				.TryGetValue(DatasetRecordDragBehavior.RecordFormat);

			droppedText = e
				.DataTransfer
				.TryGetText();
		});

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = record,
			Text = text
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		itemCount
			.Should()
			.Be(1);

		offered
			.Should()
			.Be(DragDropEffects.Copy | DragDropEffects.Move);

		drag!.Record
			.Should()
			.BeSameAs(record);

		droppedText
			.Should()
			.Be(text);
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: the end of a drag is announced once.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Ends_With_A_Message()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord(),
			Text = RandomString.Create(10)
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		// Act
		window.DragAndDrop(Start, Start + Far);

		// Assert
		drags
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a drag that fails reaches <see cref="DatasetRecordDragBehavior.ExceptionHandler" />.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Hands_A_Failed_Drag_To_The_Exception_Handler()
	{
		// Arrange
		ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

		FailingHighlightableBorder element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) => e.DragEffects = DragDropEffects.Copy);

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			ExceptionHandler = exceptionHandler,
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		exceptionHandler
			.Received(1)
			.Watch(Arg.Is<Task>(x => x.IsFaulted));
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: without a record and with a blank text there is nothing to drag.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Needs_A_Record_Or_A_Text()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = null,
			Text = " "
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		// Act
		window.DragAndDrop(Start, Start + Far);

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a drop that copies or moves, as a drop into another application does, pulses
	/// the dragged element; a refused drop does not.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Pulses_The_Element_Unless_The_Drop_Is_Refused([Values(DragDropEffects.None, DragDropEffects.Copy, DragDropEffects.Move)] DragDropEffects effects)
	{
		// Arrange
		HighlightableBorder element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) => e.DragEffects = effects);

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		element.Pulses
			.Should()
			.Be(effects == DragDropEffects.None ? 0 : 1);
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: the end of a drag is not announced while the button is still held.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Sends_No_Message_Before_The_Drop()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.MouseDown(Start, MouseButton.Left);

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		window.MouseMove(Start + Far + Far, RawInputModifiers.LeftMouseButton);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a record that the dataset editor takes does not pulse the dragged element.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Skips_The_Pulse_When_The_Editor_Takes_The_Record()
	{
		// Arrange
		ValueRecord dragged = new();

		ValueRecord other = new();

		ICommand move = Substitute.For<ICommand>();

		HighlightableBorder element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			DataContext = other,
			Height = ElementHeight,
			Width = ElementWidth
		};

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = dragged
		};

		DatasetDropRecordInsideBehavior dropBehavior = new()
		{
			MoveCommand = move,
			Records = [dragged, other]
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Interaction
			.GetBehaviors(target)
			.Add(dropBehavior);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		move
			.Received(1)
			.Execute(Arg.Any<object?>());

		element.Pulses
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a drop that copies does not pulse the dragged element when the element has
	/// come to show another record during the drag.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Drag_Skips_The_Pulse_When_The_Element_Shows_Another_Record()
	{
		// Arrange
		HighlightableBorder element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) =>
		{
			// A list scrolled during the drag reuses the view of the dragged record for another one.
			element.DataContext = new ValueRecord();

			e.DragEffects = DragDropEffects.Copy;
		});

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		element.Pulses
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a move without the left button held starts no drag.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Move_Without_The_Left_Button_Starts_Nothing()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.MouseDown(Start, MouseButton.Left);

		// Act
		window.MouseMove(Start + Far);

		window.MouseUp(Start + Far, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a press that an ancestor has already handled still starts the drag, as the
	/// header of a group handles the press it receives.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_Handled_By_An_Ancestor_Still_Drags()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		Panel ancestor = new()
		{
			Children =
			{
				element
			}
		};

		ancestor.AddHandler(
			InputElement.PointerPressedEvent,
			static (_, e) => e.Handled = true,
			RoutingStrategies.Tunnel);

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(ancestor);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		// Act
		window.DragAndDrop(Start, Start + Far);

		// Assert
		drags
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a press in a popup of the element starts no drag, though its events pass
	/// through the element.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Press_In_A_Popup_Starts_Nothing()
	{
		// Arrange
		Border content = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Popup popup = new()
		{
			Child = content
		};

		Panel element = new()
		{
			Background = Brushes.Transparent,
			Children =
			{
				popup
			},
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		HeadlessWindow.Show(element);

		popup.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		TopLevel popupRoot = TopLevel.GetTopLevel(content)!;

		Point press = content
			.TranslatePoint(Start, popupRoot)!
			.Value;

		// Act
		popupRoot.DragAndDrop(press, press + Far);

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a release ends the gesture, so a later move with the button held starts
	/// no drag.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Release_Ends_The_Gesture()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.Click(Start);

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		window.MouseUp(Start + Far, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior" />: a press of the right button starts no drag.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Right_Press_Starts_Nothing()
	{
		// Arrange
		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementWidth
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = new ValueRecord()
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(element);

		List<DatasetRecordDragEndedMessage> drags = CaptureDrags();

		window.MouseDown(Start, MouseButton.Right);

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		window.MouseUp(Start + Far, MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		drags
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.Record" />: a record with a blank text is dragged without a text.
	/// </summary>
	[AvaloniaTest]
	public void Record_Alone_Is_Dragged_Without_A_Text()
	{
		// Arrange
		ValueRecord record = new();

		DatasetRecordDrag? drag = null;

		string? droppedText = null;

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) =>
		{
			drag = e
				.DataTransfer
				.TryGetValue(DatasetRecordDragBehavior.RecordFormat);

			droppedText = e
				.DataTransfer
				.TryGetText();
		});

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = record,
			Text = " "
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		drag!.Record
			.Should()
			.BeSameAs(record);

		droppedText
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DatasetRecordDragBehavior.Text" />: a text without a record is dragged alone and can only be copied.
	/// </summary>
	[AvaloniaTest]
	public void Text_Alone_Is_Dragged_Without_A_Record()
	{
		// Arrange
		string text = RandomString.Create(10);

		DragDropEffects offered = DragDropEffects.None;

		DatasetRecordDrag? drag = null;

		string? droppedText = null;

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		Border target = new()
		{
			Background = Brushes.Transparent,
			Height = ElementHeight,
			Width = ElementWidth
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) =>
		{
			offered = e.DragEffects;

			drag = e
				.DataTransfer
				.TryGetValue(DatasetRecordDragBehavior.RecordFormat);

			droppedText = e
				.DataTransfer
				.TryGetText();
		});

		StackPanel panel = new()
		{
			Children =
			{
				element,
				target
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Top
		};

		DatasetRecordDragBehavior sut = new()
		{
			Record = null,
			Text = text
		};

		Interaction
			.GetBehaviors(element)
			.Add(sut);

		Window window = HeadlessWindow.Show(panel);

		// Act
		window.DragAndDrop(Start, OverTarget);

		// Assert
		offered
			.Should()
			.Be(DragDropEffects.Copy);

		drag
			.Should()
			.BeNull();

		droppedText
			.Should()
			.Be(text);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Records every <see cref="DatasetRecordDragEndedMessage" />, one per drag that was started.
	/// </summary>
	private static List<DatasetRecordDragEndedMessage> CaptureDrags()
	{
		List<DatasetRecordDragEndedMessage> received = [];

		WeakReferenceMessenger
			.Default
			.Register<List<DatasetRecordDragEndedMessage>, DatasetRecordDragEndedMessage>(
				received,
				static (recipient, message) => recipient.Add(message));

		return received;
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Element whose highlight pulse fails.
	/// </summary>
	private sealed class FailingHighlightableBorder : Border, IHighlightable
	{
		#region Methods
		/// <inheritdoc />
		public void PulseHighlight() => throw new InvalidOperationException();
		#endregion
	}

	/// <summary>
	/// Element that counts its highlight pulses.
	/// </summary>
	private sealed class HighlightableBorder : Border, IHighlightable
	{
		#region Properties
		/// <summary>
		/// Number of the pulses played.
		/// </summary>
		public int Pulses { get; private set; }
		#endregion

		#region Methods
		/// <inheritdoc />
		public void PulseHighlight() => Pulses++;
		#endregion
	}
	#endregion
}
