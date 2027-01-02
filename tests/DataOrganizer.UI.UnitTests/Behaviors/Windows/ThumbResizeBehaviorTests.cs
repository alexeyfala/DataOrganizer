using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Windows;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Windows;

/// <summary>
/// Tests of <see cref="ThumbResizeBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ThumbResizeBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="ThumbResizeBehavior" />: a drag of the thumb resizes the target towards the edge alone.
	/// </summary>
	[AvaloniaTest]
	[TestCase(WindowEdge.SouthEast, 210.0, 320.0)]
	[TestCase(WindowEdge.NorthWest, 190.0, 280.0)]
	[TestCase(WindowEdge.East, 210.0, 300.0)]
	public void Drag_Of_The_Thumb_Resizes_The_Target(
		WindowEdge edge,
		double width,
		double height)
	{
		// Arrange
		Thumb thumb = new()
		{
			Template = new FuncControlTemplate<Thumb>(static (_, _) => new Border
			{
				Background = Brushes.Transparent
			})
		};

		ThumbResizeBehavior sut = new()
		{
			Edge = edge,
			Height = 300.0,
			Width = 200.0
		};

		Interaction
			.GetBehaviors(thumb)
			.Add(sut);

		Window window = HeadlessWindow.Show(thumb);

		Point start = new(100.0, 100.0);

		// Act
		window.Drag(start, start + new Vector(10.0, 20.0));

		// Assert
		sut.Width
			.Should()
			.Be(width);

		sut.Height
			.Should()
			.Be(height);
	}
	#endregion
}
