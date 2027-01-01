using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="ClosePopupOnEscapeBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ClosePopupOnEscapeBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="ClosePopupOnEscapeBehavior" />: keys other than Escape are not touched.
	/// </summary>
	[AvaloniaTest]
	public void Another_Key_Is_Left_Alone()
	{
		// Arrange
		Setup setup = CreateSetup();

		setup
			.Popup
			.Open();

		// Act
		KeyEventArgs args = RaiseKeyDown(setup.Focused, Key.A);

		// Assert
		args.Handled
			.Should()
			.BeFalse();

		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnEscapeBehavior" />: Escape pressed anywhere in the window closes the open popup and goes no further.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Closes_The_Open_Popup()
	{
		// Arrange
		Setup setup = CreateSetup();

		setup
			.Popup
			.Open();

		// Act
		KeyEventArgs args = RaiseKeyDown(setup.Focused, Key.Escape);

		// Assert
		args.Handled
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClosePopupOnEscapeBehavior" />: Escape pressed inside the popup reaches the window and closes the popup.
	/// </summary>
	[AvaloniaTest]
	public void Escape_From_Inside_The_Popup_Closes_It()
	{
		// Arrange
		Setup setup = CreateSetup();

		setup
			.Popup
			.Open();

		// Act
		KeyEventArgs args = RaiseKeyDown(setup.Popup.Child!, Key.Escape);

		// Assert
		args.Handled
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClosePopupOnEscapeBehavior" />: a popup inside another one, as a note in the favorites, closes on Escape that
	/// the window takes past the outer popup, which stays open.
	/// </summary>
	[AvaloniaTest]
	public void Escape_In_The_Window_Closes_A_Popup_Inside_Another_One()
	{
		// Arrange
		TextBox focused = new();

		Popup inner = new() { Child = new TextBlock() };

		Popup outer = new()
		{
			Child = new StackPanel
			{
				Children = { inner }
			}
		};

		Window window = HeadlessWindow.Show(new StackPanel
		{
			Children = { focused, outer }
		});

		new ClosePopupOnEscapeBehavior().Attach(inner);

		HeadlessWindow.OpenNativePopup(outer);

		HeadlessWindow.OpenNativePopup(inner);

		focused.Focus();

		bool wasOpen = inner.IsOpen;

		// Act
		window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		inner.IsOpen
			.Should()
			.BeFalse();

		outer.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnEscapeBehavior" />: a detached behavior stops listening to the window.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Is_Left_Alone_After_Detaching()
	{
		// Arrange
		Setup setup = CreateSetup();

		setup
			.Popup
			.Open();

		setup
			.Behavior
			.Detach();

		// Act
		KeyEventArgs args = RaiseKeyDown(setup.Focused, Key.Escape);

		// Assert
		args.Handled
			.Should()
			.BeFalse();

		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnEscapeBehavior" />: a closed popup leaves Escape to the window.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Is_Left_Alone_After_The_Popup_Closes()
	{
		// Arrange
		Setup setup = CreateSetup();

		setup
			.Popup
			.Open();

		setup
			.Popup
			.Close();

		// Act
		KeyEventArgs args = RaiseKeyDown(setup.Focused, Key.Escape);

		// Assert
		args.Handled
			.Should()
			.BeFalse();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds an input and a closed popup in a shown window, the popup carrying the behavior.
	/// </summary>
	private static Setup CreateSetup()
	{
		TextBox focused = new();

		Popup popup = new() { Child = new TextBlock() };

		StackPanel panel = new()
		{
			Children = { focused, popup }
		};

		Window window = new() { Content = panel };

		window.Show();

		ClosePopupOnEscapeBehavior behavior = new();

		behavior.Attach(popup);

		return new()
		{
			Behavior = behavior,
			Focused = focused,
			Popup = popup
		};
	}

	/// <summary>
	/// Raises a key press on the element and returns the arguments it has been handled with.
	/// </summary>
	private static KeyEventArgs RaiseKeyDown(Interactive source, Key key)
	{
		KeyEventArgs args = new()
		{
			Key = key,
			RoutedEvent = InputElement.KeyDownEvent,
			Source = source
		};

		source.RaiseEvent(args);

		return args;
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// An input and a popup in a shown window, the popup carrying the behavior.
	/// </summary>
	private sealed record Setup
	{
		#region Properties
		/// <summary>
		/// Behavior attached to the popup.
		/// </summary>
		public required ClosePopupOnEscapeBehavior Behavior { get; init; }

		/// <summary>
		/// Input next to the popup.
		/// </summary>
		public required TextBox Focused { get; init; }

		/// <summary>
		/// Popup that carries the behavior.
		/// </summary>
		public required Popup Popup { get; init; }
		#endregion
	}
	#endregion
}
