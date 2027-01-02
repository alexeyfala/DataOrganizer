using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.NUnit;
using Avalonia.Platform;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Services;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Windows;
using NSubstitute;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Services.Views;

/// <summary>
/// Tests of <see cref="ConsoleWindowHost" /> type.
/// </summary>
[TestFixture]
internal sealed class ConsoleWindowHostTests
{
	#region Methods
	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: the saved place, size and topmost flag of the window are
	/// applied.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Applies_Saved_Placement()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ConsoleWindowSettings settings = new()
			{
				IsTopmost = true,
				Size = new(640, 480),
				X = 120,
				Y = 90
			};

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<ConsoleWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		// Act
		_ = sut.ConfigureAndShowAsync();

		// Assert
		consoleWindow.Width
			.Should()
			.Be(640);

		consoleWindow.Height
			.Should()
			.Be(480);

		consoleWindow.Position
			.Should()
			.Be(new PixelPoint(120, 90));

		consoleWindow.Topmost
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: closing the console closes the other windows too, so the
	/// application ends.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Closes_Every_Window_When_The_Console_Closes()
	{
		// Arrange
		bool isMainWindowClosed = false;

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		Window mainWindow = new();

		mainWindow.Closed += (_, _) => isMainWindowClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			lifetime
				.Windows
				.Returns([consoleWindow, mainWindow]);

			app.ApplicationLifetime = lifetime;

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		_ = sut.ConfigureAndShowAsync();

		mainWindow.Show();

		// Act
		consoleWindow.Close();

		// Assert
		isMainWindowClosed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: the call ends once the window has loaded.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Ends_Once_The_Window_Has_Loaded()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(viewFactory);
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		// Act
		Task showing = sut.ConfigureAndShowAsync();

		bool isOverBeforeTheLoad = showing.IsCompleted;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		isOverBeforeTheLoad
			.Should()
			.BeFalse();

		showing.IsCompletedSuccessfully
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: a window closed minimized opens in the normal state.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Opens_A_Window_Saved_Minimized_In_The_Normal_State()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ConsoleWindowSettings settings = new()
			{
				WindowState = WindowShowState.Minimized
			};

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<ConsoleWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		// Act
		_ = sut.ConfigureAndShowAsync();

		// Assert
		consoleWindow.WindowState
			.Should()
			.Be(WindowState.Normal);
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: without saved settings the window takes the defaults of the
	/// console settings and opens flush in the lower right corner of the primary screen.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Opens_Flush_In_The_Lower_Right_Corner_With_The_Defaults_For_The_First_Launch()
	{
		// Arrange
		ConsoleWindowSettings defaults = new();

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(viewFactory);
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		// Act
		_ = sut.ConfigureAndShowAsync();

		// Assert
		Screen screen = consoleWindow
			.Screens!
			.Primary!;

		PixelSize size = PixelSize.FromSize(consoleWindow.ClientSize, screen.Scaling);

		consoleWindow.Width
			.Should()
			.Be(defaults.Size.Width);

		consoleWindow.Height
			.Should()
			.Be(defaults.Size.Height);

		consoleWindow.Topmost
			.Should()
			.Be(defaults.IsTopmost);

		// A headless window has no frame, so its content is the whole window.
		consoleWindow.Position
			.Should()
			.Be(new PixelPoint(screen.WorkingArea.Right - size.Width, screen.WorkingArea.Bottom - size.Height));
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: a window saved off every screen opens flush in the lower
	/// right corner of the primary screen.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Places_A_Window_Saved_Off_The_Screens_Flush_In_The_Lower_Right_Corner()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// A monitor that was there in the last session is gone.
			ConsoleWindowSettings settings = new()
			{
				X = 50000,
				Y = 50000
			};

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<ConsoleWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		// Act
		_ = sut.ConfigureAndShowAsync();

		// Assert
		Screen screen = consoleWindow
			.Screens!
			.Primary!;

		PixelSize size = PixelSize.FromSize(consoleWindow.ClientSize, screen.Scaling);

		// A headless window has no frame, so its content is the whole window.
		consoleWindow.Position
			.Should()
			.Be(new PixelPoint(screen.WorkingArea.Right - size.Width, screen.WorkingArea.Bottom - size.Height));
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: closing the window saves its placement and the settings of the
	/// console.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Saves_The_Settings_When_The_Window_Closes()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		ConsoleWindowSettings? captured = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<ConsoleWindowSettings>(),
					Arg.Any<string>()))
				.Do(call => captured = call.Arg<ConsoleWindowSettings>());

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		_ = sut.ConfigureAndShowAsync();

		viewModel.FontSize = 18.0;

		viewModel.WordWrap = false;

		consoleWindow.Topmost = false;

		PixelPoint position = consoleWindow.Position;

		// Act
		consoleWindow.Close();

		// Assert
		captured
			.Should()
			.BeEquivalentTo(new ConsoleWindowSettings
			{
				FontSize = 18.0,
				IsTopmost = false,
				Size = new ConsoleWindowSettings().Size,
				WindowState = WindowShowState.Normal,
				WordWrap = false,
				X = position.X,
				Y = position.Y
			});
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.ConfigureAndShowAsync" />: a window closed maximized is saved as maximized.
	/// </summary>
	[AvaloniaTest]
	public void ConfigureAndShowAsync_Saves_The_State_Of_A_Window_Closed_Maximized()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		ConsoleWindow consoleWindow = new(viewModel);

		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ConsoleWindow>(Arg.Any<object[]>())
				.Returns(consoleWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		_ = sut.ConfigureAndShowAsync();

		consoleWindow.WindowState = WindowState.Maximized;

		// Act
		consoleWindow.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Is<ConsoleWindowSettings>(x => x.WindowState == WindowShowState.Maximized),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ConsoleWindowHost.Dispose" />: the host releases the view model of the console, which the factory leaves
	/// to its caller.
	/// </summary>
	[AvaloniaTest]
	public void Dispose_Releases_The_View_Model_Of_The_Console()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder => builder
			.RegisterType<ConsoleLog>()
			.As<IConsoleLog>());

		ConsoleViewModel viewModel = viewModelMock.Create<ConsoleViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ConsoleViewModel>()
				.Returns(viewModel);

			builder.RegisterInstance(viewFactory);
		});

		ConsoleWindowHost sut = mock.Create<ConsoleWindowHost>();

		// Act
		sut.Dispose();

		// Assert
		viewModel.IsDisposed
			.Should()
			.BeTrue();
	}
	#endregion
}
