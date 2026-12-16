using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="ExpanderDoubleClickToggleBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ExpanderDoubleClickToggleBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="ExpanderDoubleClickToggleBehavior" />: a button inside the header takes a single click, and the expander
	/// stays as it is.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_A_Button_Inside_The_Header_Reaches_The_Button()
	{
		// Arrange
		int clickCount = 0;

		Button button = new()
		{
			Content = "Copy"
		};

		button.Click += (_, _) => clickCount++;

		// A background lets the header take the presses around the button.
		Grid header = new()
		{
			Background = Brushes.Transparent,
			Children =
			{
				button
			}
		};

		Interaction
			.GetBehaviors(header)
			.Add(new ExpanderDoubleClickToggleBehavior());

		Expander expander = new()
		{
			Content = "Records",
			Header = header
		};

		Window window = HeadlessWindow.Show(expander);

		// Act
		window.Click(button);

		// Assert
		clickCount
			.Should()
			.Be(1);

		expander.IsExpanded
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ExpanderDoubleClickToggleBehavior" />: a press inside a popup of the header passes on, so that the popup
	/// closes a menu open in it and its text takes the press.
	/// </summary>
	[AvaloniaTest]
	public void Press_Inside_A_Popup_Of_The_Header_Passes_On()
	{
		// Arrange
		int presses = 0;

		Border content = new()
		{
			Background = Brushes.Transparent,
			Height = 50.0,
			Width = 50.0
		};

		Popup popup = new()
		{
			Child = content
		};

		Panel header = new()
		{
			Children =
			{
				popup
			},
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};

		header.AddHandler(InputElement.PointerPressedEvent, (_, _) => presses++);

		Interaction
			.GetBehaviors(header)
			.Add(new ExpanderDoubleClickToggleBehavior());

		Window window = HeadlessWindow.Show(header);

		popup.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Click(window.CenterOf(content));

		window.Close();

		// Assert
		presses
			.Should()
			.Be(1);
	}
	#endregion
}
