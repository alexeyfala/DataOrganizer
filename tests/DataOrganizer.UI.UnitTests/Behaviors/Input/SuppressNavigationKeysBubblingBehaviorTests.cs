using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="SuppressNavigationKeysBubblingBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SuppressNavigationKeysBubblingBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SuppressNavigationKeysBubblingBehavior" />: the other keys, the ones that move the focus and close a popup
	/// among them, still reach an outer element.
	/// </summary>
	[AvaloniaTest]
	public void Another_Key_Reaches_An_Outer_Element([Values(Key.A, Key.Escape, Key.Tab)] Key key)
	{
		// Arrange
		int received = 0;

		TextBlock pressed = new();

		Border associated = new()
		{
			Child = pressed
		};

		Border outer = new()
		{
			Child = associated
		};

		outer.KeyDown += (_, _) => received++;

		HeadlessWindow.Show(outer);

		SuppressNavigationKeysBubblingBehavior sut = new();

		sut.Attach(associated);

		// Act
		pressed.RaiseEvent(new KeyEventArgs
		{
			Key = key,
			RoutedEvent = InputElement.KeyDownEvent
		});

		// Assert
		received
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="SuppressNavigationKeysBubblingBehavior" />: a key that a list or a tree takes for its rows does not reach an
	/// outer element.
	/// </summary>
	[AvaloniaTest]
	public void RowKey_Does_Not_Reach_An_Outer_Element(
		[Values(
			Key.Add,
			Key.Divide,
			Key.Down,
			Key.End,
			Key.Enter,
			Key.Home,
			Key.Left,
			Key.Multiply,
			Key.PageDown,
			Key.PageUp,
			Key.Right,
			Key.Subtract,
			Key.Up)] Key key)
	{
		// Arrange
		int received = 0;

		TextBlock pressed = new();

		Border associated = new()
		{
			Child = pressed
		};

		Border outer = new()
		{
			Child = associated
		};

		outer.KeyDown += (_, _) => received++;

		HeadlessWindow.Show(outer);

		SuppressNavigationKeysBubblingBehavior sut = new();

		sut.Attach(associated);

		// Act
		pressed.RaiseEvent(new KeyEventArgs
		{
			Key = key,
			RoutedEvent = InputElement.KeyDownEvent
		});

		// Assert
		received
			.Should()
			.Be(0);
	}
	#endregion
}
