using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="SuppressClickBubblingBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SuppressClickBubblingBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SuppressClickBubblingBehavior" />: a click on the button does not reach the element around it.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Button_Does_Not_Reach_An_Outer_Element()
	{
		// Arrange
		int innerClicks = 0;

		int outerClicks = 0;

		Button button = new()
		{
			Content = "Pin"
		};

		button.Click += (_, _) => innerClicks++;

		Interaction
			.GetBehaviors(button)
			.Add(new SuppressClickBubblingBehavior());

		Border outer = new()
		{
			Child = button
		};

		outer.AddHandler(Button.ClickEvent, (_, _) => outerClicks++);

		Window window = HeadlessWindow.Show(outer);

		// Act
		window.Click(button);

		// Assert
		innerClicks
			.Should()
			.Be(1);

		outerClicks
			.Should()
			.Be(0);
	}
	#endregion
}
