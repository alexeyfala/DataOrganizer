using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="ActivateWindowOnPopupPressBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ActivateWindowOnPopupPressBehaviorTests
{
	#region Data
	/// <summary>
	/// A point over the content of an open popup.
	/// </summary>
	private static readonly Point Inside = new(5.0, 5.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ActivateWindowOnPopupPressBehavior" />: a press inside a popup that opens from another popup activates the
	/// window behind both.
	/// </summary>
	[AvaloniaTest]
	public void Press_Inside_A_Nested_Popup_Activates_The_Window()
	{
		// Arrange
		Popup nested = PopupFactory.CreatePopup();

		Popup outer = PopupFactory.CreatePopup(nested);

		Window window = HeadlessWindow.Show(outer);

		new ActivateWindowOnPopupPressBehavior().Attach(nested);

		HeadlessWindow.Deactivate(window);

		HeadlessWindow.OpenNativePopup(outer);

		PopupRoot nestedRoot = HeadlessWindow.OpenNativePopup(nested);

		// Act
		nestedRoot.MouseDown(Inside, MouseButton.Left);

		// Assert
		window.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ActivateWindowOnPopupPressBehavior" />: a press inside the popup of an active window does not activate the
	/// window once more.
	/// </summary>
	[AvaloniaTest]
	public void Press_Leaves_An_Active_Window_Alone()
	{
		// Arrange
		int activations = 0;

		Popup popup = PopupFactory.CreatePopup();

		Window window = HeadlessWindow.Show(popup);

		new ActivateWindowOnPopupPressBehavior().Attach(popup);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(popup);

		window.Activated += (_, _) => activations++;

		// Act
		popupRoot.MouseDown(Inside, MouseButton.Left);

		// Assert
		activations
			.Should()
			.Be(0);
	}
	#endregion
}
