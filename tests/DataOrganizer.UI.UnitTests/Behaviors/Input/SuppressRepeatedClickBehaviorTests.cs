using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="SuppressRepeatedClickBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SuppressRepeatedClickBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SuppressRepeatedClickBehavior" />: a double click clicks the button once.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Button_Clicks_It_Once()
	{
		// Arrange
		int clickCount = 0;

		Button button = new()
		{
			Content = "Open"
		};

		button.Click += (_, _) => clickCount++;

		Interaction
			.GetBehaviors(button)
			.Add(new SuppressRepeatedClickBehavior());

		Window window = HeadlessWindow.Show(button);

		// Act
		window.Click(button);

		window.Click(button);

		// Assert
		clickCount
			.Should()
			.Be(1);
	}
	#endregion
}
