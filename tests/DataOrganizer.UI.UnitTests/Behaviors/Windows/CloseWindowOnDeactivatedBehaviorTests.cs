using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Windows;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Windows;

/// <summary>
/// Tests of <see cref="CloseWindowOnDeactivatedBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class CloseWindowOnDeactivatedBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="CloseWindowOnDeactivatedBehavior" />: a click in another program closes the window, unless it is to stay
	/// open.
	/// </summary>
	[AvaloniaTest]
	[TestCase(false)]
	[TestCase(true)]
	public void Deactivation_Closes_The_Window_Unless_It_Is_To_Stay(bool keepOpen)
	{
		// Arrange
		Window window = HeadlessWindow.Show(new Border());

		Interaction
			.GetBehaviors(window)
			.Add(new CloseWindowOnDeactivatedBehavior
			{
				KeepOpen = keepOpen
			});

		// Act
		HeadlessWindow.Deactivate(window);

		// Assert
		window.IsVisible
			.Should()
			.Be(keepOpen);
	}
	#endregion
}
