using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.DragAndDrop;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.DragAndDrop;

/// <summary>
/// Tests of <see cref="AutoScrollOnDragBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class AutoScrollOnDragBehaviorTests
{
	#region Data
	/// <summary>
	/// A point of the list near its bottom edge, where a drag scrolls.
	/// </summary>
	private static readonly Point AtTheBottom = new(50.0, 95.0);

	/// <summary>
	/// A point in the middle of the list.
	/// </summary>
	private static readonly Point InTheMiddle = new(50.0, 50.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="AutoScrollOnDragBehavior" />: a press whose capture is lost, as to another window or a popup, ends the
	/// drag, so a later move to the edge scrolls nothing.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Capture_Lost_Ends_The_Drag()
	{
		// Arrange
		Window window = HeadlessWindow.Show(
			CreateList(out ScrollViewer scrollViewer),
			width: 100.0,
			height: 100.0);

		IPointer? pointer = null;

		window.AddHandler(
			InputElement.PointerPressedEvent,
			(_, e) => pointer = e.Pointer,
			RoutingStrategies.Tunnel);

		window.MouseDown(InTheMiddle, MouseButton.Left);

		pointer!.Capture(null);

		// Act
		window.MouseMove(AtTheBottom, RawInputModifiers.LeftMouseButton);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="AutoScrollOnDragBehavior" />: once the left button is released, a move to the edge scrolls nothing.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Move_After_The_Release_Keeps_The_Offset()
	{
		// Arrange
		Window window = HeadlessWindow.Show(
			CreateList(out ScrollViewer scrollViewer),
			width: 100.0,
			height: 100.0);

		window.Click(InTheMiddle);

		// Act
		window.MouseMove(AtTheBottom);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="AutoScrollOnDragBehavior" />: a move to the edge with the left button held scrolls the list by one step.
	/// </summary>
	[AvaloniaTest]
	public void Pointer_Move_With_The_Left_Button_To_The_Edge_Scrolls_The_List()
	{
		// Arrange
		Window window = HeadlessWindow.Show(
			CreateList(out ScrollViewer scrollViewer),
			width: 100.0,
			height: 100.0);

		window.MouseDown(InTheMiddle, MouseButton.Left);

		// Act
		window.MouseMove(AtTheBottom, RawInputModifiers.LeftMouseButton);

		// Assert
		scrollViewer.Offset.Y
			.Should()
			.Be(10.0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates an element with the behavior around a list higher than the window, and returns it with the scroll viewer of
	/// the list.
	/// </summary>
	private static Decorator CreateList(out ScrollViewer scrollViewer)
	{
		scrollViewer = new()
		{
			Content = new Border
			{
				Background = Brushes.Transparent,
				Height = 1000.0
			}
		};

		Decorator host = new()
		{
			Child = scrollViewer
		};

		Interaction
			.GetBehaviors(host)
			.Add(new AutoScrollOnDragBehavior());

		return host;
	}
	#endregion
}
