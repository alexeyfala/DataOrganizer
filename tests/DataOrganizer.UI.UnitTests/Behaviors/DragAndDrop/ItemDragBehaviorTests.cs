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
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Hierarchy.FilteredLists.Dto;
using DataOrganizer.UI.Behaviors.DragAndDrop;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.Behaviors.DragAndDrop;

/// <summary>
/// Tests of <see cref="ItemDragBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ItemDragBehaviorTests
{
	#region Data
	/// <summary>
	/// Height of a row of the list.
	/// </summary>
	private const double RowHeight = 40.0;

	/// <summary>
	/// A move down, far enough to start a drag at the default threshold.
	/// </summary>
	private static readonly Vector Far = new(0.0, 20.0);

	/// <summary>
	/// A point over the first row where the press happens.
	/// </summary>
	private static readonly Point Start = new(10.0, 10.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ItemDragBehavior" />: a press whose capture is lost, as to another window or a popup, ends the gesture, so
	/// a later move with the button held drags nothing.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Capture_Lost_Ends_The_Gesture()
	{
		// Arrange
		ItemsControl list = CreateList(out Border[] rows);

		Window window = HeadlessWindow.Show(list);

		IPointer? pointer = null;

		window.AddHandler(
			InputElement.PointerPressedEvent,
			(_, e) => pointer = e.Pointer,
			RoutingStrategies.Tunnel);

		window.MouseDown(Start, MouseButton.Left);

		pointer!.Capture(null);

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		// Assert
		rows[0].RenderTransform!.Value.M32
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="ItemDragBehavior" />: a row dragged past the middle of its neighbour moves the neighbour aside by its
	/// height, up for a drag down and down for a drag up.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0, 20.0, -RowHeight)]
	[TestCase(2, -20.0, RowHeight)]
	public void Pointer_Move_Past_The_Middle_Of_A_Neighbour_Moves_It_Aside(
		int dragged,
		double offset,
		double expected)
	{
		// Arrange
		ItemsControl list = CreateList(out Border[] rows);

		Window window = HeadlessWindow.Show(list);

		Point start = new(10.0, (dragged * RowHeight) + 10.0);

		window.MouseDown(start, MouseButton.Left);

		// Act
		window.MouseMove(start + new Vector(0.0, offset), RawInputModifiers.LeftMouseButton);

		// Assert
		rows[1].RenderTransform!.Value.M32
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ItemDragBehavior" />: a move with the left button held past the threshold carries the pressed row along.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Move_With_The_Left_Button_Carries_The_Row()
	{
		// Arrange
		ItemsControl list = CreateList(out Border[] rows);

		Window window = HeadlessWindow.Show(list);

		window.MouseDown(Start, MouseButton.Left);

		// Act
		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		// Assert
		rows[0].RenderTransform!.Value.M32
			.Should()
			.Be(Far.Y);
	}

	/// <summary>
	/// <see cref="ItemDragBehavior" />: a drag that starts in a popup of a row moves no row, though the events of the popup
	/// pass through the row.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Release_After_A_Drag_From_A_Popup_Of_A_Row_Reports_No_Move()
	{
		// Arrange
		List<IndexMove> moves = [];

		Border content = new()
		{
			Background = Brushes.Transparent,
			Height = RowHeight,
			Width = 100.0
		};

		Popup popup = new()
		{
			Child = content
		};

		ItemsControl list = CreateList(out Border[] rows, new RelayCommand<IndexMove>(moves.Add));

		rows[0].Child = popup;

		Window window = HeadlessWindow.Show(list);

		popup.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		Point start = content
			.TranslatePoint(Start, window)!
			.Value;

		Point end = start + Far;

		window.MouseDown(start, MouseButton.Left);

		window.MouseMove(end, RawInputModifiers.LeftMouseButton);

		// Act
		window.MouseUp(end, MouseButton.Left);

		// Assert
		moves
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ItemDragBehavior" />: the release of a row dragged past the middle of its neighbour reports the move of
	/// the row to the place of the neighbour.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0, 20.0)]
	[TestCase(2, -20.0)]
	public void Pointer_Release_After_A_Move_Past_A_Neighbour_Reports_The_Move(int dragged, double offset)
	{
		// Arrange
		List<IndexMove> moves = [];

		ItemsControl list = CreateList(out _, new RelayCommand<IndexMove>(moves.Add));

		Window window = HeadlessWindow.Show(list);

		Point start = new(10.0, (dragged * RowHeight) + 10.0);

		Point end = start + new Vector(0.0, offset);

		window.MouseDown(start, MouseButton.Left);

		window.MouseMove(end, RawInputModifiers.LeftMouseButton);

		// Act
		window.MouseUp(end, MouseButton.Left);

		// Assert
		moves
			.Should()
			.Equal(new IndexMove
			{
				DraggedIndex = dragged,
				TargetIndex = 1
			});
	}

	/// <summary>
	/// <see cref="ItemDragBehavior" />: the move is reported before the release reaches the row, not once the row has lost
	/// the capture after it.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Release_Reports_The_Move_Before_It_Reaches_The_Row()
	{
		// Arrange
		List<IndexMove> moves = [];

		int movesAtRelease = 0;

		ItemsControl list = CreateList(out Border[] rows, new RelayCommand<IndexMove>(moves.Add));

		rows[0].AddHandler(InputElement.PointerReleasedEvent, (_, _) => movesAtRelease = moves.Count);

		Window window = HeadlessWindow.Show(list);

		window.MouseDown(Start, MouseButton.Left);

		window.MouseMove(Start + Far, RawInputModifiers.LeftMouseButton);

		// Act
		window.MouseUp(Start + Far, MouseButton.Left);

		// Assert
		movesAtRelease
			.Should()
			.Be(1);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a list of three rows, each with the behavior that reports its moves to <paramref name="command" />, and
	/// returns it with the rows.
	/// </summary>
	private static ItemsControl CreateList(out Border[] rows, IRelayCommand? command = null)
	{
		rows = [CreateRow(), CreateRow(), CreateRow()];

		foreach (Border row in rows)
		{
			Interaction
				.GetBehaviors(row)
				.Add(new ItemDragBehavior
				{
					ItemDraggedCommand = command,
					Orientation = Orientation.Vertical
				});
		}

		return new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Items =
			{
				rows[0],
				rows[1],
				rows[2]
			},
			VerticalAlignment = VerticalAlignment.Top,
			Width = 100.0
		};
	}

	/// <summary>
	/// Creates a row that the pointer hits.
	/// </summary>
	private static Border CreateRow()
	{
		return new()
		{
			Background = Brushes.Transparent,
			Height = RowHeight
		};
	}
	#endregion
}
