using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="SuppressContextRequestBubblingBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SuppressContextRequestBubblingBehaviorTests
{
	#region Data
	/// <summary>
	/// A point over the inner element.
	/// </summary>
	private static readonly Point Inside = new(25.0, 25.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SuppressContextRequestBubblingBehavior" />: a right click inside the associated element opens no menu of
	/// an element around it.
	/// </summary>
	[AvaloniaTest]
	public void RightClick_Inside_Opens_No_Menu_Of_An_Outer_Element()
	{
		// Arrange
		Flyout outerMenu = new()
		{
			Content = new TextBlock
			{
				Text = "Item"
			}
		};

		Border inner = new()
		{
			Background = Brushes.Transparent,
			Height = 50.0,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Width = 50.0
		};

		Window window = HeadlessWindow.Show(new Border
		{
			Child = inner,
			ContextFlyout = outerMenu
		});

		SuppressContextRequestBubblingBehavior sut = new();

		sut.Attach(inner);

		// Act
		window.Click(Inside, MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		outerMenu.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SuppressContextRequestBubblingBehavior" />: an element inside the associated element still opens its own
	/// menu on a right click.
	/// </summary>
	[AvaloniaTest]
	public void RightClick_Inside_Opens_The_Menu_Of_The_Element_Under_The_Pointer()
	{
		// Arrange
		Flyout innerMenu = new()
		{
			Content = new TextBlock
			{
				Text = "Item"
			}
		};

		Border associated = new()
		{
			Child = new Border
			{
				Background = Brushes.Transparent,
				ContextFlyout = innerMenu,
				Height = 50.0,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
				Width = 50.0
			}
		};

		Window window = HeadlessWindow.Show(associated);

		SuppressContextRequestBubblingBehavior sut = new();

		sut.Attach(associated);

		// Act
		window.Click(Inside, MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		innerMenu.IsOpen
			.Should()
			.BeTrue();
	}
	#endregion
}
