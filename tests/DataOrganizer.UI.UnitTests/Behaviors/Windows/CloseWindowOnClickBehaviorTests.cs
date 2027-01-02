using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Windows;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Windows;

/// <summary>
/// Tests of <see cref="CloseWindowOnClickBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class CloseWindowOnClickBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="CloseWindowOnClickBehavior" />: a click on the button closes the window, unless it is to stay open.
	/// </summary>
	[AvaloniaTest]
	[TestCase(false)]
	[TestCase(true)]
	public void Click_Closes_The_Window_Unless_It_Is_To_Stay(bool keepOpen)
	{
		// Arrange
		Button button = new()
		{
			Content = "Paste"
		};

		Window window = HeadlessWindow.Show(button);

		Interaction
			.GetBehaviors(button)
			.Add(new CloseWindowOnClickBehavior
			{
				KeepOpen = keepOpen,
				Window = window
			});

		// Act
		window.Click(button);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		window.IsVisible
			.Should()
			.Be(keepOpen);
	}
	#endregion
}
