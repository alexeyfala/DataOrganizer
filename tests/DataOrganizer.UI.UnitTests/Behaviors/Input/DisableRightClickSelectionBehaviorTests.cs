using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="DisableRightClickSelectionBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class DisableRightClickSelectionBehaviorTests
{
	#region Data
	/// <summary>
	/// Height and width of the elements of a test.
	/// </summary>
	private const double ElementSize = 50.0;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DisableRightClickSelectionBehavior" />: a right press inside a popup of the element passes on, so that the
	/// popup closes a menu open in it.
	/// </summary>
	[AvaloniaTest]
	public void RightPress_Inside_A_Popup_Of_The_Element_Passes_On()
	{
		// Arrange
		int presses = 0;

		Border content = new()
		{
			Background = Brushes.Transparent,
			Height = ElementSize,
			Width = ElementSize
		};

		Popup popup = new()
		{
			Child = content
		};

		Panel element = new()
		{
			Children =
			{
				popup
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};

		element.AddHandler(InputElement.PointerPressedEvent, (_, _) => presses++);

		DisableRightClickSelectionBehavior sut = new();

		sut.Attach(element);

		Window window = HeadlessWindow.Show(element);

		popup.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Click(window.CenterOf(content), MouseButton.Right);

		window.Close();

		// Assert
		presses
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="DisableRightClickSelectionBehavior" />: a right press on the element is taken before it reaches the
	/// element, so that it selects nothing.
	/// </summary>
	[AvaloniaTest]
	public void RightPress_On_The_Element_Is_Taken()
	{
		// Arrange
		int presses = 0;

		Border element = new()
		{
			Background = Brushes.Transparent,
			Height = ElementSize,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = ElementSize
		};

		element.AddHandler(InputElement.PointerPressedEvent, (_, _) => presses++);

		DisableRightClickSelectionBehavior sut = new();

		sut.Attach(element);

		Window window = HeadlessWindow.Show(element);

		// Act
		window.Click(new Point(ElementSize / 2.0, ElementSize / 2.0), MouseButton.Right);

		window.Close();

		// Assert
		presses
			.Should()
			.Be(0);
	}
	#endregion
}
