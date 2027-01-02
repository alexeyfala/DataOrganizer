using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Windows;
using DataOrganizer.UI.UnitTests.TestHelpers;
using NSubstitute;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Behaviors.Windows;

/// <summary>
/// Tests of <see cref="WindowResizeBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class WindowResizeBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="WindowResizeBehavior" />: a press of the left button hands the resize of the window towards the edge to
	/// the system, and a press of another button does nothing.
	/// </summary>
	[AvaloniaTest]
	[TestCase(MouseButton.Left, 1)]
	[TestCase(MouseButton.Right, 0)]
	public void Pointer_Press_Starts_A_Resize_Of_The_Window(MouseButton button, int count)
	{
		// Arrange
		IWindowImpl platformWindow = Substitute.For<IWindowImpl>();

		Window target = new();

		// The headless window drops the resize without a trace.
		typeof(TopLevel)
			.GetProperty(nameof(TopLevel.PlatformImpl))!
			.SetValue(target, platformWindow);

		Border grip = new()
		{
			Background = Brushes.Transparent
		};

		Interaction
			.GetBehaviors(grip)
			.Add(new WindowResizeBehavior
			{
				Edge = WindowEdge.SouthEast,
				Window = target
			});

		Window window = HeadlessWindow.Show(grip);

		platformWindow.ClearReceivedCalls();

		// Act
		window.Click(window.CenterOf(grip), button);

		// Assert
		// Avalonia's reference assemblies hide the members of the interface.
		platformWindow.ReceivedCalls().Count(static x => x.GetMethodInfo().Name == nameof(Window.BeginResizeDrag)
			&& x.GetArguments()[0] is WindowEdge.SouthEast)
			.Should()
			.Be(count);
	}
	#endregion
}
