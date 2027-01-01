using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors;

/// <summary>
/// Tests of <see cref="BottomPanelRowBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class BottomPanelRowBehaviorTests
{
	#region Data
	/// <summary>
	/// Height of the row under the panel.
	/// </summary>
	private const double StatusHeight = 25.0;

	/// <summary>
	/// Height of a window where two thirds are the closer limit.
	/// </summary>
	private const double TallWindow = 900.0;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="BottomPanelRowBehavior.IsOpen" />: the row takes the height of the open panel and nothing once it closes,
	/// which leaves the height itself as it was.
	/// </summary>
	[AvaloniaTest]
	public void IsOpen_Gives_The_Row_Its_Height_And_Takes_It_Back()
	{
		// Arrange
		Grid grid = CreateGrid();

		BottomPanelRowBehavior sut = new()
		{
			PanelHeight = 240.0,
			Row = 1
		};

		Interaction
			.GetBehaviors(grid)
			.Add(sut);

		HeadlessWindow.Show(grid, height: TallWindow);

		// Act
		sut.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		double openHeight = grid.RowDefinitions[1].ActualHeight;

		sut.IsOpen = false;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		openHeight
			.Should()
			.Be(240.0);

		grid.RowDefinitions[1].ActualHeight
			.Should()
			.Be(0.0);

		sut.PanelHeight
			.Should()
			.Be(240.0);
	}

	/// <summary>
	/// <see cref="BottomPanelRowBehavior.IsOpen" />: a panel opened before its window shows keeps its height.
	/// </summary>
	[AvaloniaTest]
	public void IsOpen_Set_Before_The_Window_Shows_Keeps_The_Height()
	{
		// Arrange
		Grid grid = CreateGrid();

		BottomPanelRowBehavior sut = new()
		{
			IsOpen = true,
			PanelHeight = 500.0,
			Row = 1
		};

		Interaction
			.GetBehaviors(grid)
			.Add(sut);

		// Act
		HeadlessWindow.Show(grid, height: TallWindow);

		// Assert
		sut.PanelHeight
			.Should()
			.Be(500.0);
	}

	/// <summary>
	/// <see cref="BottomPanelRowBehavior.PanelHeight" />: a height out of the limits opens at the closest one: two thirds of
	/// the window, 120 px left above the panel in a low window, and the least height of the panel.
	/// </summary>
	[TestCase(TallWindow, 800.0, 600.0)]
	[TestCase(400.0, 800.0, 255.0)]
	[TestCase(TallWindow, 50.0, 168.0)]
	[AvaloniaTest]
	public void PanelHeight_Opens_Within_The_Limits(
		double windowHeight,
		double panelHeight,
		double expected)
	{
		// Arrange
		Grid grid = CreateGrid();

		BottomPanelRowBehavior sut = new()
		{
			PanelHeight = panelHeight,
			Row = 1
		};

		Interaction
			.GetBehaviors(grid)
			.Add(sut);

		HeadlessWindow.Show(grid, height: windowHeight);

		// Act
		sut.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		grid.RowDefinitions[1].ActualHeight
			.Should()
			.BeApproximately(expected, 0.01);

		sut.PanelHeight
			.Should()
			.BeApproximately(expected, 0.01);
	}

	/// <summary>
	/// <see cref="BottomPanelRowBehavior.PanelHeight" />: a closed panel opens as high as it was left after the window was
	/// low and grew again.
	/// </summary>
	[AvaloniaTest]
	public void PanelHeight_Outlives_A_Low_Window_While_Closed()
	{
		// Arrange
		Grid grid = CreateGrid();

		BottomPanelRowBehavior sut = new()
		{
			PanelHeight = 500.0,
			Row = 1
		};

		Interaction
			.GetBehaviors(grid)
			.Add(sut);

		Window window = HeadlessWindow.Show(grid, height: TallWindow);

		Resize(window, 400.0);

		Resize(window, TallWindow);

		// Act
		sut.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		grid.RowDefinitions[1].ActualHeight
			.Should()
			.Be(500.0);
	}

	/// <summary>
	/// <see cref="BottomPanelRowBehavior.PanelHeight" />: a window that gets low lowers the open panel, and the panel stays
	/// so when the window grows again.
	/// </summary>
	[AvaloniaTest]
	public void PanelHeight_Stays_Lowered_After_The_Window_Grows_Again()
	{
		// Arrange
		Grid grid = CreateGrid();

		BottomPanelRowBehavior sut = new()
		{
			PanelHeight = 500.0,
			Row = 1
		};

		Interaction
			.GetBehaviors(grid)
			.Add(sut);

		Window window = HeadlessWindow.Show(grid, height: TallWindow);

		sut.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Resize(window, 400.0);

		double lowered = grid.RowDefinitions[1].ActualHeight;

		Resize(window, TallWindow);

		// Assert
		lowered
			.Should()
			.Be(255.0);

		grid.RowDefinitions[1].ActualHeight
			.Should()
			.Be(255.0);

		sut.PanelHeight
			.Should()
			.Be(255.0);
	}

	/// <summary>
	/// <see cref="BottomPanelRowBehavior.PanelHeight" />: a drag of the splitter changes the height and stops at the limits.
	/// </summary>
	[TestCase(-100.0, 400.0)]
	[TestCase(-800.0, 600.0)]
	[TestCase(290.0, 168.0)]
	[AvaloniaTest]
	public void Pointer_Drag_Of_The_Splitter_Changes_The_Height_Within_The_Limits(double shift, double expected)
	{
		// Arrange
		Grid grid = CreateGrid();

		GridSplitter splitter = new()
		{
			Background = Brushes.Transparent,
			Height = 8.0,
			ResizeDirection = GridResizeDirection.Rows,
			VerticalAlignment = VerticalAlignment.Top
		};

		Grid.SetRow(splitter, 1);

		grid
			.Children
			.Add(splitter);

		BottomPanelRowBehavior sut = new()
		{
			PanelHeight = 300.0,
			Row = 1
		};

		Interaction
			.GetBehaviors(grid)
			.Add(sut);

		Window window = HeadlessWindow.Show(grid, height: TallWindow);

		sut.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		Point start = window.CenterOf(splitter);

		// Act
		window.Drag(start, start + new Vector(0.0, shift));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.PanelHeight
			.Should()
			.BeApproximately(expected, 0.01);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a grid with a star row, the row of the panel and a row under it.
	/// </summary>
	private static Grid CreateGrid()
	{
		Border status = new()
		{
			Height = StatusHeight
		};

		Grid.SetRow(status, 2);

		return new()
		{
			Children =
			{
				status
			},
			RowDefinitions = [with("*,0,Auto")]
		};
	}

	/// <summary>
	/// Gives a window a height and lets the layout settle.
	/// </summary>
	private static void Resize(Window window, double height)
	{
		window.Height = height;

		Dispatcher
			.UIThread
			.RunJobs();
	}
	#endregion
}
