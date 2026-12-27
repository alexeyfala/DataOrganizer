using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="ReturnFocusOnHideBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ReturnFocusOnHideBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="ReturnFocusOnHideBehavior" />: the focus that came to the element straight from another window goes back to
	/// the place it had in the window of the element.
	/// </summary>
	[AvaloniaTest]
	public void IsVisible_Off_Keeps_The_Focus_In_Its_Window()
	{
		// Arrange
		TextBox outside = new();

		TextBox inside = new();

		TextBox foreign = new();

		StackPanel panel = new()
		{
			Children =
			{
				inside
			}
		};

		Interaction
			.GetBehaviors(panel)
			.Add(new ReturnFocusOnHideBehavior());

		HeadlessWindow.Show(new StackPanel
		{
			Children =
			{
				outside,
				panel
			}
		});

		outside.Focus();

		HeadlessWindow.Show(foreign);

		foreign.Focus();

		inside.Focus();

		// Act
		panel.IsVisible = false;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		outside.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ReturnFocusOnHideBehavior" />: the focus moved out of the element before the hiding stays where it is.
	/// </summary>
	[AvaloniaTest]
	public void IsVisible_Off_Leaves_The_Focus_Taken_Elsewhere()
	{
		// Arrange
		TextBox before = new();

		TextBox after = new();

		TextBox inside = new();

		StackPanel panel = new()
		{
			Children =
			{
				inside
			}
		};

		Interaction
			.GetBehaviors(panel)
			.Add(new ReturnFocusOnHideBehavior());

		HeadlessWindow.Show(new StackPanel
		{
			Children =
			{
				before,
				after,
				panel
			}
		});

		before.Focus();

		inside.Focus();

		after.Focus();

		// Act
		panel.IsVisible = false;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		after.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ReturnFocusOnHideBehavior" />: the focus lost with the hiding goes back to the element it came from, also
	/// after it moved inside.
	/// </summary>
	[AvaloniaTest]
	public void IsVisible_Off_Returns_The_Focus_To_The_Element_It_Came_From()
	{
		// Arrange
		TextBox outside = new();

		TextBox first = new();

		TextBox second = new();

		StackPanel panel = new()
		{
			Children =
			{
				first,
				second
			}
		};

		Interaction
			.GetBehaviors(panel)
			.Add(new ReturnFocusOnHideBehavior());

		HeadlessWindow.Show(new StackPanel
		{
			Children =
			{
				outside,
				panel
			}
		});

		outside.Focus();

		first.Focus();

		second.Focus();

		// Act
		panel.IsVisible = false;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		outside.IsFocused
			.Should()
			.BeTrue();
	}
	#endregion
}
