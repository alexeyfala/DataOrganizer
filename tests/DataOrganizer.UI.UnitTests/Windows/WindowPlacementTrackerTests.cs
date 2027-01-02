using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.Windows;

namespace DataOrganizer.UI.UnitTests.Windows;

/// <summary>
/// Tests of <see cref="WindowPlacementTracker" /> type.
/// </summary>
[TestFixture]
internal sealed class WindowPlacementTrackerTests
{
	#region Methods
	/// <summary>
	/// <see cref="WindowPlacementTracker.Position" />: a maximized window the system restores, which moves before it reports
	/// the new state, gives the place it came to.
	/// </summary>
	[AvaloniaTest]
	public void Position_Follows_A_Window_Restored_By_The_System()
	{
		// Arrange
		PlainWindow window = new()
		{
			Height = 480,
			Width = 640
		};

		WindowPlacementTracker sut = WindowPlacementTracker.Attach(window);

		window.Position = new PixelPoint(120, 90);

		window.Show();

		window.WindowState = WindowState.Maximized;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Position = new PixelPoint(200, 150);

		window.WindowState = WindowState.Normal;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		PixelPoint result = sut.Position;

		// Assert
		result
			.Should()
			.Be(new PixelPoint(200, 150));
	}

	/// <summary>
	/// <see cref="WindowPlacementTracker.Position" />: a shown window the system maximizes, which moves before it reports
	/// the new state, keeps its normal position.
	/// </summary>
	[AvaloniaTest]
	public void Position_Keeps_The_Normal_Position_Of_A_Window_Maximized_By_The_System()
	{
		// Arrange
		PlainWindow window = new()
		{
			Height = 480,
			Width = 640
		};

		WindowPlacementTracker sut = WindowPlacementTracker.Attach(window);

		window.Show();

		window.Position = new PixelPoint(120, 90);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Position = new PixelPoint(-8, -8);

		window.WindowState = WindowState.Maximized;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		PixelPoint result = sut.Position;

		// Assert
		result
			.Should()
			.Be(new PixelPoint(120, 90));
	}

	/// <summary>
	/// <see cref="WindowPlacementTracker.Position" />: a window opened maximized keeps the position it was given before its
	/// first show.
	/// </summary>
	[AvaloniaTest]
	public void Position_Keeps_The_Normal_Position_Of_A_Window_Opened_Maximized()
	{
		// Arrange
		PlainWindow window = new()
		{
			Height = 480,
			Width = 640
		};

		WindowPlacementTracker sut = WindowPlacementTracker.Attach(window);

		window.Position = new PixelPoint(120, 90);

		window.WindowState = WindowState.Maximized;

		window.Show();

		// The headless platform leaves a maximized window where it is, so the test moves it as Windows does.
		window.Position = new PixelPoint(-8, -8);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		PixelPoint result = sut.Position;

		// Assert
		result
			.Should()
			.Be(new PixelPoint(120, 90));
	}

	/// <summary>
	/// <see cref="WindowPlacementTracker.ShowState" />: the state of the window is reported for the settings, a minimized
	/// window as a normal one.
	/// </summary>
	[AvaloniaTest]
	[TestCase(WindowState.Normal, WindowShowState.Normal)]
	[TestCase(WindowState.Minimized, WindowShowState.Normal)]
	[TestCase(WindowState.Maximized, WindowShowState.Maximized)]
	[TestCase(WindowState.FullScreen, WindowShowState.FullScreen)]
	public void ShowState_Reports_The_State_To_Store(WindowState state, WindowShowState expected)
	{
		// Arrange
		Window window = new()
		{
			WindowState = state
		};

		WindowPlacementTracker sut = WindowPlacementTracker.Attach(window);

		// Act
		WindowShowState result = sut.ShowState;

		// Assert
		result
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="WindowPlacementTracker.Size" />: a shown window the system maximizes, which takes the size of the screen
	/// before it reports the new state, keeps its normal size.
	/// </summary>
	[AvaloniaTest]
	public void Size_Keeps_The_Normal_Size_Of_A_Window_Maximized_By_The_System()
	{
		// Arrange
		PlainWindow window = new()
		{
			Height = 480,
			Width = 640
		};

		WindowPlacementTracker sut = WindowPlacementTracker.Attach(window);

		window.Show();

		// The size differs from the one before the show, so the tracker has to follow the shown window.
		window.Width = 700;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Width = 1920;

		window.Height = 1032;

		// The headless platform resizes on the dispatcher: the new size is reported here, while its tracking still waits.
		Dispatcher
			.UIThread
			.RunJobs(DispatcherPriority.Default);

		window.WindowState = WindowState.Maximized;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		System.Drawing.Size result = sut.Size;

		// Assert
		result
			.Should()
			.Be(new System.Drawing.Size(700, 480));
	}

	/// <summary>
	/// <see cref="WindowPlacementTracker.Size" />: a window opened maximized keeps the size it was given before its first
	/// show.
	/// </summary>
	[AvaloniaTest]
	public void Size_Keeps_The_Normal_Size_Of_A_Window_Opened_Maximized()
	{
		// Arrange
		PlainWindow window = new();

		WindowPlacementTracker sut = WindowPlacementTracker.Attach(window);

		window.Width = 640;

		window.Height = 480;

		window.WindowState = WindowState.Maximized;

		window.Show();

		// The headless platform keeps the size of a maximized window, so the test gives it the one of the screen.
		window.Width = 1920;

		window.Height = 1032;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		System.Drawing.Size result = sut.Size;

		// Assert
		result
			.Should()
			.Be(new System.Drawing.Size(640, 480));
	}
	#endregion
}
