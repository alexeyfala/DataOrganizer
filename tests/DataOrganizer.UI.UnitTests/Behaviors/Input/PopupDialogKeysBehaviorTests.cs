using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="PopupDialogKeysBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class PopupDialogKeysBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="PopupDialogKeysBehavior" />: Enter in a native popup clicks its default button.
	/// </summary>
	[AvaloniaTest]
	public void Enter_Clicks_The_Default_Button_Of_A_Native_Popup()
	{
		// Arrange
		int clicks = 0;

		TextBox input = new();

		Button button = new()
		{
			IsDefault = true
		};

		button.Click += (_, _) => clicks++;

		StackPanel content = new()
		{
			Children =
			{
				input,
				button
			}
		};

		Interaction
			.GetBehaviors(content)
			.Add(new PopupDialogKeysBehavior());

		Popup popup = new()
		{
			Child = content
		};

		Window window = HeadlessWindow.Show(popup);

		HeadlessWindow.OpenNativePopup(popup);

		input.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Closed before the assertion, otherwise the focus stays in the popup for the following tests.
		popup.Close();

		// Assert
		clicks
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="PopupDialogKeysBehavior" />: a new line that the focused text box takes for itself does not click the
	/// default button.
	/// </summary>
	[AvaloniaTest]
	public void Enter_Taken_By_The_Focused_Control_Leaves_The_Default_Button_Alone()
	{
		// Arrange
		int clicks = 0;

		TextBox input = new()
		{
			AcceptsReturn = true
		};

		Button button = new()
		{
			IsDefault = true
		};

		button.Click += (_, _) => clicks++;

		StackPanel content = new()
		{
			Children =
			{
				input,
				button
			}
		};

		Interaction
			.GetBehaviors(content)
			.Add(new PopupDialogKeysBehavior());

		Popup popup = new()
		{
			Child = content
		};

		Window window = HeadlessWindow.Show(popup);

		HeadlessWindow.OpenNativePopup(popup);

		input.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Closed before the assertion, otherwise the focus stays in the popup for the following tests.
		popup.Close();

		// Assert
		clicks
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="PopupDialogKeysBehavior" />: Escape in a native popup clicks its cancel button.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Clicks_The_Cancel_Button_Of_A_Native_Popup()
	{
		// Arrange
		int clicks = 0;

		TextBox input = new();

		Button button = new()
		{
			IsCancel = true
		};

		button.Click += (_, _) => clicks++;

		StackPanel content = new()
		{
			Children =
			{
				input,
				button
			}
		};

		Interaction
			.GetBehaviors(content)
			.Add(new PopupDialogKeysBehavior());

		Popup popup = new()
		{
			Child = content
		};

		Window window = HeadlessWindow.Show(popup);

		HeadlessWindow.OpenNativePopup(popup);

		input.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Closed before the assertion, otherwise the focus stays in the popup for the following tests.
		popup.Close();

		// Assert
		clicks
			.Should()
			.Be(1);
	}
	#endregion
}
