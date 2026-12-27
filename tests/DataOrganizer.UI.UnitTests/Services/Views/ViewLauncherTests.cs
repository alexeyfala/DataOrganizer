using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactions.Core;
using Avalonia.Xaml.Interactions.Custom;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Favorites.Dto;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.AppInstance.Messages;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Services;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Infrastructure.WindowContracts.Enums;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Dto;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Messages;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Views;
using DataOrganizer.UI.Windows;
using DataOrganizer.Workflows.AppLifecycle.Services;
using Material.Styles.Controls;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Services.Views;

/// <summary>
/// Tests of <see cref="ViewLauncher" /> type.
/// </summary>
[TestFixture]
internal sealed class ViewLauncherTests
{
	#region Methods
	/// <summary>
	/// <see cref="ViewLauncher.ActivateMainWindow" />: the minimized main window comes back from the taskbar on top of the
	/// notepad.
	/// </summary>
	[AvaloniaTest]
	public void ActivateMainWindow_Restores_The_Main_Window()
	{
		// Arrange
		TestMainWindow mainWindow = new()
		{
			WindowState = WindowState.Minimized
		};

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad, mainWindow]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		mainWindow.Show();

		notepad.Show();

		// Act
		sut.ActivateMainWindow();

		WindowState state = mainWindow.WindowState;

		Window[] windows = [mainWindow, notepad];

		Window.SortWindowsByZOrder(windows);

		// Closed before the assertions: a closed notepad takes its dialog host out of the list every headless test shares.
		notepad.Close();

		// Assert
		state
			.Should()
			.Be(WindowState.Normal);

		windows[^1]
			.Should()
			.BeSameAs(mainWindow);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CenterMainWindow" />: the main window moves to the center of the working area of the
	/// screen of the owner.
	/// </summary>
	[AvaloniaTest]
	public void CenterMainWindow_Centers_The_Main_Window_On_The_Screen_Of_The_Owner()
	{
		// Arrange
		TestMainWindow mainWindow = new()
		{
			Height = 300.0,
			Width = 400.0
		};

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad, mainWindow]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		mainWindow.Show();

		// Act
		sut.CenterMainWindow();

		// Assert
		PixelRect bounds = new(mainWindow.Position, new PixelSize(400, 300));

		bounds.Center
			.Should()
			.Be(notepad.Screens!.Primary!.WorkingArea.Center);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CenterMainWindow" />: a maximized main window stays on its own screen.
	/// </summary>
	[AvaloniaTest]
	public void CenterMainWindow_Leaves_A_Maximized_Main_Window_In_Place()
	{
		// Arrange
		PixelPoint position = new(5, 5);

		TestMainWindow mainWindow = new()
		{
			Position = position,
			WindowState = WindowState.Maximized
		};

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad, mainWindow]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		mainWindow.Show();

		// Act
		sut.CenterMainWindow();

		// Assert
		mainWindow.Position
			.Should()
			.Be(position);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CenterNotepadWindow" />: the open notepad moves to the center of the working area of the
	/// screen of the owner.
	/// </summary>
	[AvaloniaTest]
	public void CenterNotepadWindow_Centers_The_Notepad_On_The_Screen_Of_The_Owner()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel)
		{
			Height = 300.0,
			Width = 400.0
		};

		TestMainWindow owner = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad, owner]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		notepad.Show();

		// Act
		sut.CenterNotepadWindow();

		PixelRect bounds = new(notepad.Position, new PixelSize(400, 300));

		// Closed before the assertion: a closed notepad takes its dialog host out of the list every headless test shares.
		notepad.Close();

		// Assert
		bounds.Center
			.Should()
			.Be(owner.Screens!.Primary!.WorkingArea.Center);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CenterNotepadWindow" />: a maximized notepad stays on its own screen.
	/// </summary>
	[AvaloniaTest]
	public void CenterNotepadWindow_Leaves_A_Maximized_Notepad_In_Place()
	{
		// Arrange
		PixelPoint position = new(5, 5);

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel)
		{
			Position = position,
			WindowState = WindowState.Maximized
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad, new TestMainWindow()]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		notepad.Show();

		// Act
		sut.CenterNotepadWindow();

		PixelPoint actual = notepad.Position;

		// Closed before the assertion: a closed notepad takes its dialog host out of the list every headless test shares.
		notepad.Close();

		// Assert
		actual
			.Should()
			.Be(position);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CloseSecondaryWindowsAsync" />: a console whose log is not saved yet is closed, so that it
	/// saves the log.
	/// </summary>
	[AvaloniaTest]
	public async Task CloseSecondaryWindowsAsync_Closes_A_Console_With_An_Unsaved_Log()
	{
		// Arrange
		bool isClosed = false;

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

		ConsoleWindow console = new(viewModel);

		console.Closed += (_, _) => isClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns(_ => isClosed ? [] : [console]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		console.Show();

		// Act
		await sut.CloseSecondaryWindowsAsync();

		// Assert
		isClosed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CloseSecondaryWindowsAsync" />: the notepad is closed, so that it saves its settings.
	/// </summary>
	[AvaloniaTest]
	public async Task CloseSecondaryWindowsAsync_Closes_The_Notepad()
	{
		// Arrange
		bool isClosed = false;

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel);

		notepad.Closed += (_, _) => isClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		notepad.Show();

		// Act
		await sut.CloseSecondaryWindowsAsync();

		// Assert
		isClosed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CloseSecondaryWindowsAsync" />: the wait for a console that puts its closing off ends as
	/// the console closes, with no pause after it.
	/// </summary>
	[AvaloniaTest]
	public void CloseSecondaryWindowsAsync_Ends_As_The_Console_Closes()
	{
		// Arrange
		bool canClose = false;

		bool isClosed = false;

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

		ConsoleWindow console = new(viewModel);

		console.Closing += (_, e) => e.Cancel = !canClose;

		console.Closed += (_, _) => isClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns(_ => isClosed ? [] : [console]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		console.Show();

		Task closing = sut.CloseSecondaryWindowsAsync();

		bool wasCompleted = closing.IsCompleted;

		// Act
		canClose = true;

		console.Close();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		wasCompleted
			.Should()
			.BeFalse();

		closing.IsCompleted
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CloseSecondaryWindowsAsync" />: a console that has saved its log is left to its own closing.
	/// </summary>
	[AvaloniaTest]
	public async Task CloseSecondaryWindowsAsync_Leaves_A_Console_That_Saved_Its_Log()
	{
		// Arrange
		bool isClosed = false;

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

		viewModel.IsSaved = true;

		ConsoleWindow console = new(viewModel);

		console.Closed += (_, _) => isClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns(_ => isClosed ? [] : [console]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		console.Show();

		// Act
		await sut.CloseSecondaryWindowsAsync();

		bool isLeftOpen = !isClosed;

		console.Close();

		// Assert
		isLeftOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the exit item of the menu, which closes the window, asks for the exit
	/// of the application once.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Asks_For_The_Exit_Once_When_The_Exit_Menu_Item_Is_Clicked()
	{
		// Arrange
		int sentCount = 0;

		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<ExitAppMessage>(this, (_, _) => sentCount++);

		// The editor lives as long as the test, as the window saves it when it closes. It shares the messenger, so a
		// request sent by the view model is counted too.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(messenger);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.Show();

		// The menu is in the side drawer, which the user opens first.
		window.ViewModel.IsLeftDrawerOpened = true;

		Dispatcher
			.UIThread
			.RunJobs();

		FlyoutButton exitItem = FindMenuItemThatClosesTheWindow(window, asksFirst: false);

		// Act
		exitItem.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

		// Assert
		sentCount
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a window that the shutting down application closes asks for the exit
	/// of the application.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Asks_For_The_Exit_When_The_Application_Shuts_Down()
	{
		// Arrange
		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		// The desktop lifetime closes its windows by code, with the reason of the shutdown.
		MethodInfo closeCore = typeof(Window).GetMethod("CloseCore", BindingFlags.Instance | BindingFlags.NonPublic)!;

		// Act
		closeCore.Invoke(window, [WindowCloseReason.ApplicationShutdown, true, false]);

		// Assert
		sent
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the close button of the window, which closes it by code, asks for the
	/// exit of the application.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Asks_For_The_Exit_When_The_Close_Button_Is_Clicked()
	{
		// Arrange
		bool isClosed = false;

		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.Closed += (_, _) => isClosed = true;

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button closeButton = FindCloseButton(window);

		// Act
		closeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

		// Assert
		isClosed
			.Should()
			.BeTrue();

		sent
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a window the user closes asks for the exit of the application.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Asks_For_The_Exit_When_The_User_Closes_The_Window()
	{
		// Arrange
		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		// The window is closed the way the system closes it for the user, on Alt+F4 or from the taskbar.
		Func<WindowCloseReason, bool> closeByUser = (Func<WindowCloseReason, bool>)typeof(IWindowImpl)
			.GetProperty("Closing")!
			.GetValue(window.PlatformImpl)!;

		// Act
		closeByUser(WindowCloseReason.WindowClosing);

		// Assert
		sent
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the restart item of the menu asks for the restart, then closes the
	/// window, which asks for the exit of the application once.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Asks_For_The_Restart_Before_The_Exit_When_The_Restart_Menu_Item_Is_Clicked()
	{
		// Arrange
		List<string> sent = [];

		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<RestartAppMessage>(this, (_, _) => sent.Add("restart"));

		messenger.Register<ExitAppMessage>(this, (_, _) => sent.Add("exit"));

		// The editor lives as long as the test, as the window saves it when it closes. It shares the messenger, so a
		// request sent by the view model is counted too.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(messenger);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.Show();

		// The menu is in the side drawer, which the user opens first.
		window.ViewModel.IsLeftDrawerOpened = true;

		Dispatcher
			.UIThread
			.RunJobs();

		FlyoutButton restartItem = FindMenuItemThatClosesTheWindow(window, asksFirst: true);

		// Act
		restartItem.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

		// Assert
		sent
			.Should()
			.Equal("restart", "exit");
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a window saved off every screen opens in the center of the screen.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Centers_A_Window_Saved_Off_The_Screens()
	{
		// Arrange
		EditorWindowSettings settings = new()
		{
			IsReadOnly = false,
			IsTopmost = false,
			NavigationColumnWidth = 200.0,
			Size = new(700, 500),
			WindowState = WindowShowState.Normal,
			X = 50000,
			Y = 50000
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.WindowStartupLocation
			.Should()
			.Be(WindowStartupLocation.CenterScreen);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: default size, centered location and navigation column width are used on first launch.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Creates_Window_With_Default_Settings_For_The_First_Launch()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.Width
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Width);

		window.Height
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Height);

		window.WindowStartupLocation
			.Should()
			.Be(WindowStartupLocation.CenterScreen);

		window.ViewModel.NavigationColumnWidth
			.Should()
			.Be(window.Width / 3.0);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the view model of the window is disposed when the window closes.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Disposes_The_View_Model_When_The_Window_Closes()
	{
		// Arrange
		// The editor lives as long as the test, as the window disposes it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		// Act
		window.Close();

		// Assert
		window.ViewModel.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a window saved without a size takes the default one, and its
	/// navigation column a third of it.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Gives_The_Default_Size_Without_A_Saved_One()
	{
		// Arrange
		EditorWindowSettings settings = new()
		{
			IsReadOnly = false,
			IsTopmost = false,
			NavigationColumnWidth = 0.0,
			Size = new(0, 0),
			WindowState = WindowShowState.Normal,
			X = 100,
			Y = 100
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.Width
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Width);

		window.Height
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Height);

		window.ViewModel.NavigationColumnWidth
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Width / 3.0);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the editor view model is initialized from saved settings.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Initializes_The_ViewModel_From_Saved_Settings()
	{
		// Arrange
		int positiveValue = RandomValues.CreateInt(100, 300);

		EditorWindowSettings settings = new()
		{
			IsReadOnly = true,
			IsTopmost = true,
			NavigationColumnWidth = positiveValue - 20,
			Size = new(positiveValue, positiveValue),
			WindowState = WindowShowState.Normal,
			X = positiveValue,
			Y = positiveValue
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.ViewModel.IsReadOnly
			.Should()
			.Be(settings.IsReadOnly);

		window.ViewModel.NavigationColumnWidth
			.Should()
			.Be(settings.NavigationColumnWidth);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: selecting again the object selected before leaves the read-only mode
	/// of the open editors alone.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Leaves_The_Read_Only_Mode_Alone_While_Selecting()
	{
		// Arrange
		List<EditorReadOnlyModeChangedMessage> received = [];

		FileDto selected = ItemDtoFactory.CreateFileDto();

		// The editor lives as long as the test, as it follows its tree while it does.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IMessenger messenger = new StrongReferenceMessenger();

			messenger.Register<EditorReadOnlyModeChangedMessage>(
				received,
				static (recipient, message) => ((List<EditorReadOnlyModeChangedMessage>)recipient).Add(message));

			builder.RegisterInstance(messenger);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.Add(selected);

			windowMock
				.Create<ISessionTreeState>()
				.SetSelected(selected.Id, true);

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.CreateEditorWindow();

		// Assert
		received
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a window closed minimized opens in the normal state.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Opens_A_Window_Saved_Minimized_In_The_Normal_State()
	{
		// Arrange
		EditorWindowSettings settings = new()
		{
			IsReadOnly = false,
			IsTopmost = false,
			NavigationColumnWidth = 200.0,
			Size = new(700, 500),
			WindowState = WindowShowState.Minimized,
			X = 100,
			Y = 100
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.WindowState
			.Should()
			.Be(WindowState.Normal);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the window takes the position, the size, the state and the topmost
	/// switch saved for it.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Places_The_Window_From_Saved_Settings()
	{
		// Arrange
		int positiveValue = RandomValues.CreateInt(100, 300);

		EditorWindowSettings settings = new()
		{
			IsReadOnly = false,
			IsTopmost = true,
			NavigationColumnWidth = positiveValue - 20,
			Size = new(positiveValue, positiveValue),
			WindowState = WindowShowState.Normal,
			X = positiveValue,
			Y = positiveValue
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.Position
			.Should()
			.Be(new PixelPoint(positiveValue, positiveValue));

		window.Width
			.Should()
			.Be(settings.Size.Width);

		window.Height
			.Should()
			.Be(settings.Size.Height);

		window.WindowState
			.Should()
			.Be(WindowState.Normal);

		window.Topmost
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a window saved at zero or negative coordinates, as at the edge of
	/// the screen or on a screen left of the main one, comes back there.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0, 0)]
	[TestCase(-50, 100)]
	public void CreateEditorWindow_Restores_A_Window_Saved_At_Zero_Or_Negative_Coordinates(int x, int y)
	{
		// Arrange
		EditorWindowSettings settings = new()
		{
			IsReadOnly = false,
			IsTopmost = false,
			NavigationColumnWidth = 200.0,
			Size = new(700, 500),
			WindowState = WindowShowState.Normal,
			X = x,
			Y = y
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			// The window stands elsewhere, so only the restore brings it to the stored position.
			editorWindow.Position = new PixelPoint(200, 150);

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.Position
			.Should()
			.Be(new PixelPoint(x, y));
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a closing window saves its settings before it asks for the exit of the
	/// application.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Saves_Settings_Before_It_Asks_For_The_Exit()
	{
		// Arrange
		List<string> steps = [];

		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<ExitAppMessage>(this, (_, _) => steps.Add("exit"));

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			windowSettings.Write(Arg.Do<EditorWindowSettings>(_ => steps.Add("save")));

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowSettings);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		// Act
		window.Close();

		// Assert
		steps
			.Should()
			.Equal("save", "exit");
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: closing the window serializes the editor settings and the current
	/// window kind to JSON files.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Saves_Settings_When_The_Window_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.Topmost = true;

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Is<EditorWindowSettings>(x => x.IsTopmost),
			Arg.Any<string>());

		jsonFileStore.Received(1).Write(
			WindowKind.Editor,
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: closing the window saves the copy history with the item chosen in its
	/// list.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Saves_The_Chosen_Copy_History_Item_When_The_Window_Closes()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(2)];

		Guid savedItemId = default;

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<CopyHistoryViewSettings>(),
					Arg.Any<string>()))
				.Do(call => savedItemId = call.Arg<CopyHistoryViewSettings>().SelectedItemId);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.AddRange(files);

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance<ICopyHistoryStore>(windowMock.Create<CopyHistory>());

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		CopyHistory copyHistory = windowMock.Create<CopyHistory>();

		copyHistory.Add(files[1], showAtOnce: false);

		copyHistory.Add(files[0], showAtOnce: false);

		CopyHistoryViewModel copyHistoryList = windowMock.Create<CopyHistoryViewModel>();

		// The stored selection comes back through the dispatcher before the choice.
		Dispatcher
			.UIThread
			.RunJobs();

		copyHistoryList.SelectedItem = files[1];

		// Act
		window.Close();

		// Assert
		savedItemId
			.Should()
			.Be(files[1].Id);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: closing the window saves the width of its navigation column.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Saves_The_Navigation_Column_Width_When_The_Window_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.ViewModel.NavigationColumnWidth = 222.0;

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Is<EditorWindowSettings>(x => x.NavigationColumnWidth == 222.0),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: an object shown when the editor opens takes the place of the object
	/// selected before, and both are saved from the loaded window.
	/// </summary>
	[AvaloniaTest]
	public async Task CreateEditorWindow_Saves_The_Object_Shown_In_Place_Of_The_Object_Selected_Before([Values] bool isSelectedHidden)
	{
		// Arrange
		List<SavedSelection> saved = [];

		EditorWindow? window = null;

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FileDto selected = ItemDtoFactory.CreateFileDto();

		FileDto shown = ItemDtoFactory.CreateFileDto();

		WorkSession session = new();

		session.SetSelected(selected.Id, true);

		List<ExplorerItemDtoBase> hierarchy = [folder, shown];

		// A row in a collapsed folder is never shown, so the tree cannot clear it.
		if (isSelectedHidden)
		{
			selected.Parent = folder;

			folder
				.Children
				.Add(selected);
		}
		else
		{
			hierarchy.Insert(0, selected);
		}

		// The editor lives as long as the test, as it follows its tree while it does.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

			propertyWriter
				.When(x => x.UpdateIsSelectedAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<bool>()))
				.Do(call => saved.Add(new()
				{
					Id = call.ArgAt<ExplorerItemDtoBase>(0).Id,
					IsLoaded = window?.IsLoaded ?? false,
					IsSelected = call.ArgAt<bool>(1)
				}));

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.AddRange(hierarchy);

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			// The wait for the window to load follows a clock that stands still, so only the load can end it.
			Interaction
				.GetBehaviors(editorWindow.GetLogicalDescendants().OfType<TreeView>().Single())
				.OfType<ExplorerItemSignalsBehavior>()
				.Single()
				.TimeProvider = new FakeTimeProvider();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		window = sut.CreateEditorWindow(shown.Id);

		window.Show();

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(
				() => window.ViewModel.SelectedNode?.Model == shown,
				millisecondsDelay: 20,
				maxRepeats: 250);

		window.Close();

		// Assert
		session.IsSelected(selected.Id)
			.Should()
			.BeFalse();

		session.IsSelected(shown.Id)
			.Should()
			.BeTrue();

		// The tree may clear and mark the object shown once more while it moves its selection, so the last write of
		// each object counts.
		saved.Where(x => x.Id == selected.Id).Select(x => x.IsSelected)
			.Should()
			.EndWith(false);

		saved.Where(x => x.Id == shown.Id).Select(x => x.IsSelected)
			.Should()
			.EndWith(true);

		saved
			.Should()
			.OnlyContain(x => x.IsLoaded);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: closing the window saves the read-only mode for the next editor.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Saves_The_Read_Only_Mode_When_The_Window_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.ViewModel.IsReadOnly = true;

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Is<EditorWindowSettings>(x => x.IsReadOnly),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: a maximized window is saved as maximized when it closes.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Saves_The_State_Of_A_Maximized_Window_When_It_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		window.WindowState = WindowState.Maximized;

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Is<EditorWindowSettings>(x => x.WindowState == WindowShowState.Maximized),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the object the user selects in the tree of an editor is selected again
	/// when the next editor opens.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Selects_The_Object_Chosen_In_The_Previous_Editor()
	{
		// Arrange
		FileDto chosen = ItemDtoFactory.CreateFileDto();

		// The editors live as long as the test, as they follow their tree while they do.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using ILifetimeScope nextScope = windowMock
			.Container
			.BeginLifetimeScope();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.AddRange([ItemDtoFactory.CreateFileDto(), chosen]);

			EditorViewModel first = windowMock.Create<EditorViewModel>();

			EditorViewModel next = nextScope.Resolve<EditorViewModel>();

			EditorWindow firstWindow = windowMock.Create<EditorWindow>(TypedParameter.From(first));

			EditorWindow nextWindow = nextScope.Resolve<EditorWindow>(TypedParameter.From(next));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(first, next);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(firstWindow, nextWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow previous = sut.CreateEditorWindow();

		previous.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		previous
			.FindTreeItem(chosen)!
			.SetCurrentValue(TreeViewItem.IsSelectedProperty, true);

		Dispatcher
			.UIThread
			.RunJobs();

		previous.Close();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		bool isSelected = window.FindTreeItem(chosen) is { IsSelected: true };

		window.Close();

		// Assert
		isSelected
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the object selected before is selected again also when another object
	/// is to be shown, so the object shown takes its place as any other choice does.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Selects_The_Object_Selected_Before_Also_When_Another_Is_To_Be_Shown()
	{
		// Arrange
		FileDto selected = ItemDtoFactory.CreateFileDto();

		// The editor lives as long as the test, as it follows its tree while it does.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.Add(selected);

			windowMock
				.Create<ISessionTreeState>()
				.SetSelected(selected.Id, true);

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		// An object the tree does not hold, so that the show ends at once.
		EditorWindow window = sut.CreateEditorWindow(Guid.NewGuid());

		// Assert
		window.ViewModel.SelectedNode!.Model
			.Should()
			.BeSameAs(selected);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the object selected when the editor was open last is selected again
	/// without being saved once more.
	/// </summary>
	[AvaloniaTest]
	public async Task CreateEditorWindow_Selects_The_Object_Selected_Before_Without_Saving_It()
	{
		// Arrange
		FileDto selected = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		// The editor lives as long as the test, as it follows its tree while it does.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.Add(selected);

			windowMock
				.Create<ISessionTreeState>()
				.SetSelected(selected.Id, true);

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.ViewModel.SelectedNode!.Model
			.Should()
			.BeSameAs(selected);

		await propertyWriter.DidNotReceive().UpdateIsSelectedAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the editor lists the files the operating system runs.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Shows_The_Executing_Files()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder =>
			{
				IExecutionEngine engine = Substitute.For<IExecutionEngine>();

				engine
					.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
					.Returns(true);

				windowBuilder.RegisterInstance(engine);

				windowBuilder
					.RegisterType<ExecutingFiles>()
					.As<IExecutingFiles>()
					.As<IFileExecutor>()
					.SingleInstance();

				windowBuilder
					.RegisterType<WorkSession>()
					.AsImplementedInterfaces()
					.SingleInstance();
			});

			// The file runs before the editor opens, as it does when the favorites switch back to the editor.
			_ = windowMock
				.Create<IFileExecutor>()
				.ExecuteAsync(new ExecuteFileParameters
				{
					Contents = [],
					File = file,
					IsReadOnly = false
				});

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.ViewModel.ExecutingFiles
			.Should()
			.Equal(file);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateEditorWindow" />: the editor opens in the read-only mode of the saved settings.
	/// </summary>
	[AvaloniaTest]
	public void CreateEditorWindow_Takes_The_Read_Only_Mode_From_Saved_Settings()
	{
		// Arrange
		EditorWindowSettings settings = new()
		{
			IsReadOnly = true,
			IsTopmost = false,
			NavigationColumnWidth = 200.0,
			Size = new(800, 600),
			WindowState = WindowShowState.Normal,
			X = 100,
			Y = 100
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<EditorWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		EditorWindow window = sut.CreateEditorWindow();

		// Assert
		window.ViewModel.IsReadOnly
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: the close button of the window, which closes it by code, asks
	/// for the exit of the application.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Asks_For_The_Exit_When_The_Close_Button_Is_Clicked()
	{
		// Arrange
		bool isClosed = false;

		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		window.Closed += (_, _) => isClosed = true;

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button closeButton = FindCloseButton(window);

		// Act
		closeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

		// Assert
		isClosed
			.Should()
			.BeTrue();

		sent
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: a window the user closes asks for the exit of the application.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Asks_For_The_Exit_When_The_User_Closes_The_Window()
	{
		// Arrange
		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		// The window is closed the way the system closes it for the user, on Alt+F4 or from the taskbar.
		Func<WindowCloseReason, bool> closeByUser = (Func<WindowCloseReason, bool>)typeof(IWindowImpl)
			.GetProperty("Closing")!
			.GetValue(window.PlatformImpl)!;

		// Act
		closeByUser(WindowCloseReason.WindowClosing);

		// Assert
		sent
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: a window saved off every screen opens in the center of the
	/// screen.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Centers_A_Window_Saved_Off_The_Screens()
	{
		// Arrange
		FavoritesWindowSettings settings = new()
		{
			PopupHeight = 250.0,
			PopupWidth = 500.0,
			X = 50000,
			Y = 50000
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<FavoritesWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Assert
		window.WindowStartupLocation
			.Should()
			.Be(WindowStartupLocation.CenterScreen);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: default popup size, navigation column width and empty selected category are used on first launch.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Creates_Window_With_Default_Settings_For_The_First_Launch()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Assert
		window.WindowStartupLocation
			.Should()
			.Be(WindowStartupLocation.CenterScreen);

		window.ViewModel.PopupHeight
			.Should()
			.Be(250.0);

		window.ViewModel.PopupWidth
			.Should()
			.Be(window.ViewModel.PopupHeight * 2.0);

		window.ViewModel.FavoritesSettings.NavigationColumnWidth
			.Should()
			.Be(window.ViewModel.PopupWidth / 2.0);

		window.ViewModel.FavoritesSettings.SelectedCategoryId
			.Should()
			.Be(Guid.Empty);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: the favorites view model is initialized from saved settings.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Initializes_The_ViewModel_From_Saved_Settings()
	{
		// Arrange
		int positiveValue = RandomValues.CreateInt(100, 300);

		FavoritesWindowSettings settings = new()
		{
			PopupHeight = positiveValue,
			PopupWidth = positiveValue,
			X = positiveValue,
			Y = positiveValue
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<FavoritesWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Assert
		window.ViewModel.PopupWidth
			.Should()
			.Be(settings.PopupWidth);

		window.ViewModel.PopupHeight
			.Should()
			.Be(settings.PopupHeight);
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: the window takes the position saved for it.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Places_The_Window_From_Saved_Settings()
	{
		// Arrange
		int positiveValue = RandomValues.CreateInt(100, 300);

		FavoritesWindowSettings settings = new()
		{
			PopupHeight = positiveValue,
			PopupWidth = positiveValue,
			X = positiveValue,
			Y = positiveValue
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<FavoritesWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Assert
		window.Position
			.Should()
			.Be(new PixelPoint(positiveValue, positiveValue));
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: a window saved at zero or negative coordinates, as at the edge
	/// of the screen or on a screen left of the main one, comes back there.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0, 0)]
	[TestCase(-50, 100)]
	public void CreateFavoritesWindow_Restores_A_Window_Saved_At_Zero_Or_Negative_Coordinates(int x, int y)
	{
		// Arrange
		FavoritesWindowSettings settings = new()
		{
			PopupHeight = 250.0,
			PopupWidth = 500.0,
			X = x,
			Y = y
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			// The window stands elsewhere, so only the restore brings it to the stored position.
			favoritesWindow.Position = new PixelPoint(200, 150);

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<FavoritesWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Assert
		window.Position
			.Should()
			.Be(new PixelPoint(x, y));
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: the favorites come back from their own settings also when the
	/// settings of the window are missing.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Restores_The_Favorites_Without_Window_Settings()
	{
		// Arrange
		FavoritesViewSettings favoritesSettings = new()
		{
			NavigationColumnWidth = 180.0,
			OrderedCategoryIds = [.. RandomValues.CreateGuids(5)],
			SelectedCategoryId = Guid.NewGuid(),
			SelectedPairs = [.. FavoriteFactory.CreateFavoriteSelections(5)]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			// The scenario: the file of the window is missing, while the one of the favorites is there.
			jsonFileStore
				.Read<FavoritesWindowSettings>(Arg.Any<string>())
				.Returns((FavoritesWindowSettings?)null);

			jsonFileStore
				.Read<FavoritesViewSettings>(Arg.Any<string>())
				.Returns(favoritesSettings);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Assert
		// The categories come from the hierarchy, not from the settings being applied.
		window.ViewModel.FavoritesSettings
			.Should()
			.BeEquivalentTo(favoritesSettings, static options => options.Excluding(x => x.Categories));
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: a closing window saves its settings before it asks for the exit of
	/// the application.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Saves_Settings_Before_It_Asks_For_The_Exit()
	{
		// Arrange
		List<string> steps = [];

		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<ExitAppMessage>(this, (_, _) => steps.Add("exit"));

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			windowSettings.Write(Arg.Do<FavoritesWindowSettings>(_ => steps.Add("save")));

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowSettings);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		// Act
		window.Close();

		// Assert
		steps
			.Should()
			.Equal("save", "exit");
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: closing the window clears the favorites collections and
	/// serializes the settings with the current window kind to JSON files.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Saves_Settings_When_The_Window_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		window
			.ViewModel
			.FavoritesSettings
			.Categories
			.AddRange(FavoriteFactory.CreateFavoriteCategories(5));

		window
			.ViewModel
			.FavoritesSettings
			.SelectedPairs
			.AddRange(FavoriteFactory.CreateFavoriteSelections(5));

		// Act
		window.Close();

		// Assert
		window.ViewModel.FavoritesSettings.Categories
			.Should()
			.BeEmpty();

		window.ViewModel.FavoritesSettings.OrderedCategoryIds
			.Should()
			.BeEmpty();

		window.ViewModel.FavoritesSettings.SelectedPairs
			.Should()
			.BeEmpty();

		jsonFileStore.Received(1).Write(
			Arg.Any<FavoritesWindowSettings>(),
			Arg.Any<string>());

		jsonFileStore.Received(1).Write(
			WindowKind.Favorites,
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.CreateFavoritesWindow" />: closing the window saves the category chosen in the popup, fixed
	/// or not.
	/// </summary>
	[AvaloniaTest]
	public void CreateFavoritesWindow_Saves_The_Chosen_Category_When_The_Window_Closes([Values] bool isPopupFixed)
	{
		// Arrange
		FavoriteCategory[] categories = [.. FavoriteFactory.CreateFavoriteCategories(2)];

		Guid savedCategoryId = default;

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<FavoritesViewSettings>(),
					Arg.Any<string>()))
				.Do(call => savedCategoryId = call.Arg<FavoritesViewSettings>().SelectedCategoryId);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		window
			.ViewModel
			.FavoritesSettings
			.Categories
			.AddRange(categories);

		window.ViewModel.IsPopupFixed = isPopupFixed;

		window
			.ViewModel
			.ShowFavorites();

		SelectedFavoritesViewModel favorites = window
			.ViewModel
			.SelectedFavorites!;

		// The stored selection comes back through the dispatcher before the choice.
		Dispatcher
			.UIThread
			.RunJobs();

		favorites.SelectedCategory = categories[1];

		// Act
		window.Close();

		// Assert
		savedCategoryId
			.Should()
			.Be(categories[1].Id);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: saved size and position settings are applied to the window.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Applies_Saved_Settings()
	{
		// Arrange
		int positiveValue = RandomValues.CreateInt(330, 500);

		ClipboardLogWindowSettings settings = new()
		{
			KeepOpen = true,
			Size = new(positiveValue, positiveValue),
			X = 10,
			Y = 10
		};

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<ClipboardLogWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		window.Width
			.Should()
			.Be(positiveValue);

		window.Height
			.Should()
			.Be(positiveValue);

		window.Position
			.Should()
			.Be(new PixelPoint(10, 10));

		window.ViewModel
			.KeepOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: the view model of the window is disposed when the window
	/// closes, so that it no longer listens to the messages.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Disposes_The_View_Model_When_The_Window_Closes()
	{
		// Arrange
		IMessenger messenger = new StrongReferenceMessenger();

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);

			builder.RegisterInstance(messenger);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		await sut.ShowClipboardLogWindowAsync();

		// Act
		window.Close();

		// Assert
		messenger.IsRegistered<ClipboardLogEntryCountChangedMessage>(window.ViewModel)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: an already-open window is focused instead of opening a duplicate.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Focuses_Existing_Window()
	{
		// Arrange
		using AutoMock windowMock = AutoMock.GetLoose(windowBuilder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			windowBuilder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogViewModel viewModel = windowMock.Create<ClipboardLogViewModel>();

		ClipboardLogWindow existing = windowMock.Create<ClipboardLogWindow>(TypedParameter.From(viewModel));

		IViewFactory viewFactory = Substitute.For<IViewFactory>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([existing, new TestMainWindow()]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		viewFactory
			.DidNotReceive()
			.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: a window saved without a size keeps the size its markup
	/// gives it.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Keeps_Its_Own_Size_Without_A_Saved_One()
	{
		// Arrange
		ClipboardLogWindow markup = new();

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			ClipboardLogWindowSettings settings = new()
			{
				Size = new(0, 0),
				X = 10,
				Y = 10
			};

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<ClipboardLogWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		window.Width
			.Should()
			.Be(markup.Width);

		window.Height
			.Should()
			.Be(markup.Height);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: without saved settings the window opens in the lower right
	/// corner of the screen of the owner, apart from its edges.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Opens_In_The_Corner_For_The_First_Launch()
	{
		// Arrange
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		Window owner = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(owner);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		Screen screen = owner
			.Screens!
			.Primary!;

		PixelRect bounds = new(window.Position, PixelSize.FromSize(new Size(window.Width, window.Height), screen.Scaling));

		screen.WorkingArea.Contains(bounds)
			.Should()
			.BeTrue();

		bounds.Center.X
			.Should()
			.BeGreaterThan(screen.WorkingArea.Center.X);

		bounds.Center.Y
			.Should()
			.BeGreaterThan(screen.WorkingArea.Center.Y);

		bounds.Right
			.Should()
			.BeLessThan(screen.WorkingArea.Right);

		bounds.Bottom
			.Should()
			.BeLessThan(screen.WorkingArea.Bottom);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: a window saved off every screen opens in the lower right
	/// corner of the screen of the owner.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Places_A_Window_Saved_Off_The_Screens_In_The_Corner()
	{
		// Arrange
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		Window owner = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			ClipboardLogWindowSettings settings = new()
			{
				Size = new(400, 300),
				X = 50000,
				Y = 50000
			};

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<ClipboardLogWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(owner);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		Screen screen = owner
			.Screens!
			.Primary!;

		PixelRect bounds = new(window.Position, PixelSize.FromSize(new Size(window.Width, window.Height), screen.Scaling));

		screen.WorkingArea.Contains(bounds)
			.Should()
			.BeTrue();

		bounds.Center.X
			.Should()
			.BeGreaterThan(screen.WorkingArea.Center.X);

		bounds.Center.Y
			.Should()
			.BeGreaterThan(screen.WorkingArea.Center.Y);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: a window without saved settings opens in the lower right
	/// corner of the screen of the main window.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Places_A_Window_Without_Settings_In_The_Corner()
	{
		// Arrange
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		Window owner = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(owner);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		Screen screen = owner
			.Screens!
			.Primary!;

		PixelRect bounds = new(window.Position, PixelSize.FromSize(new Size(window.Width, window.Height), screen.Scaling));

		screen.WorkingArea.Contains(bounds)
			.Should()
			.BeTrue();

		bounds.Center.X
			.Should()
			.BeGreaterThan(screen.WorkingArea.Center.X);

		bounds.Center.Y
			.Should()
			.BeGreaterThan(screen.WorkingArea.Center.Y);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: closing the window serializes its settings to a JSON file.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Saves_Settings_When_The_Window_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		await sut.ShowClipboardLogWindowAsync();

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Any<ClipboardLogWindowSettings>(),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: closing the window saves its keep-open flag.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Saves_The_Keep_Open_Flag_When_The_Window_Closes()
	{
		// Arrange
		ClipboardLogWindowSettings? captured = null;

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

			clipboardLogService
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLogService);
		});

		ClipboardLogWindow window = windowMock.Create<ClipboardLogWindow>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<ClipboardLogWindowSettings>(),
					Arg.Any<string>()))
				.Do(call => captured = call.Arg<ClipboardLogWindowSettings>());

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		await sut.ShowClipboardLogWindowAsync();

		window.ViewModel.KeepOpen = true;

		// Act
		window.Close();

		// Assert
		captured
			.Should()
			.NotBeNull();

		captured.KeepOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowClipboardLogWindowAsync" />: the saved history is opened before the window shows it.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowClipboardLogWindowAsync_Unlocks_The_Saved_History()
	{
		// Arrange
		IClipboardHistoryUnlocker unlocker = Substitute.For<IClipboardHistoryUnlocker>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder =>
			{
				IClipboardLogService clipboardLogService = Substitute.For<IClipboardLogService>();

				clipboardLogService
					.Entries
					.Returns([]);

				windowBuilder.RegisterInstance(clipboardLogService);
			});

			ClipboardLogViewModel viewModel = windowMock.Create<ClipboardLogViewModel>();

			ClipboardLogWindow clipboardWindow = windowMock.Create<ClipboardLogWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<ClipboardLogViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<ClipboardLogWindow>(Arg.Any<object[]>())
				.Returns(clipboardWindow);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		await sut.ShowClipboardLogWindowAsync();

		// Assert
		await unlocker
			.Received(1)
			.UnlockIfRequiredAsync();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowMainWindow" />: the editor window is shown when the saved main window is a value the
	/// application does not know.
	/// </summary>
	[AvaloniaTest]
	public void ShowMainWindow_Shows_The_Editor_For_An_Unknown_Saved_Window()
	{
		// Arrange
		EditorWindow? editorWindow = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			// A number past the enumeration, which a damaged or hand-edited file gives.
			jsonFileStore
				.Read<WindowKind>(Arg.Any<string>())
				.Returns((WindowKind)2);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowMainWindow();

		bool isShown = editorWindow!.IsVisible;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		editorWindow.Close();

		// Assert
		isShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowMainWindow" />: the editor window is shown when no main window was saved.
	/// </summary>
	[AvaloniaTest]
	public void ShowMainWindow_Shows_The_Editor_Without_Settings()
	{
		// Arrange
		EditorWindow? editorWindow = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowMainWindow();

		bool isShown = editorWindow!.IsVisible;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		editorWindow.Close();

		// Assert
		isShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowMainWindow" />: the editor window is shown when it is the saved main window.
	/// </summary>
	[AvaloniaTest]
	public void ShowMainWindow_Shows_The_Saved_Editor()
	{
		// Arrange
		EditorWindow? editorWindow = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<WindowKind>(Arg.Any<string>())
				.Returns(WindowKind.Editor);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowMainWindow();

		bool isShown = editorWindow!.IsVisible;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		editorWindow.Close();

		// Assert
		isShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowMainWindow" />: the favorites window is shown when it is the saved main window.
	/// </summary>
	[AvaloniaTest]
	public void ShowMainWindow_Shows_The_Saved_Favorites()
	{
		// Arrange
		FavoritesWindow? favoritesWindow = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			using AutoMock windowMock = AutoMock.GetLoose(windowBuilder => windowBuilder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance());

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<WindowKind>(Arg.Any<string>())
				.Returns(WindowKind.Favorites);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowMainWindow();

		bool isShown = favoritesWindow!.IsVisible;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		favoritesWindow.Close();

		// Assert
		isShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the saved size, position and topmost flag are applied to the window.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Applies_Saved_Settings()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			NotepadWindowSettings settings = new()
			{
				IsTopmost = true,
				Size = new(500, 400),
				WindowState = WindowShowState.Normal,
				X = 30,
				Y = 40
			};

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<NotepadWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		PixelPoint position = window.Position;

		// Closed before the assertions: a closed notepad takes its dialog host out of the list every headless test shares.
		window.Close();

		// Assert
		window.Width
			.Should()
			.Be(500.0);

		window.Height
			.Should()
			.Be(400.0);

		position
			.Should()
			.Be(new PixelPoint(30, 40));

		window.Topmost
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: a window saved off every screen opens in the center of the screen of
	/// the owner.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Centers_A_Window_Saved_Off_The_Screens()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		Window owner = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			NotepadWindowSettings settings = new()
			{
				IsTopmost = false,
				Size = new(500, 400),
				WindowState = WindowShowState.Normal,
				X = -20000,
				Y = -20000
			};

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<NotepadWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(owner);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		PixelRect bounds = new(window.Position, new PixelSize(500, 400));

		// Closed before the assertion: a closed notepad takes its dialog host out of the list every headless test shares.
		window.Close();

		// Assert
		bounds.Center
			.Should()
			.Be(owner.Screens!.Primary!.WorkingArea.Center);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the view model of the window is disposed when the window closes.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Disposes_The_View_Model_When_The_Window_Closes()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		sut.ShowNotepadWindow();

		// Act
		window.Close();

		// Assert
		window.ViewModel.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: without an open notepad a new one is opened.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Opens_A_New_Notepad()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(notepad.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(notepad);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		bool isVisible = notepad.IsVisible;

		// Closed before the assertion: a closed notepad takes its dialog host out of the list every headless test shares.
		notepad.Close();

		// Assert
		isVisible
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: without saved settings the window takes the default size and opens
	/// in the center of the screen of the owner.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Opens_Centered_With_The_Default_Size_For_The_First_Launch()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		Window owner = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(owner);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		PixelRect bounds = new(
			window.Position,
			new PixelSize(WindowPlacementHelper.DefaultWindowSize.Width, WindowPlacementHelper.DefaultWindowSize.Height));

		// Closed before the assertions: a closed notepad takes its dialog host out of the list every headless test shares.
		window.Close();

		// Assert
		window.Width
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Width);

		window.Height
			.Should()
			.Be(WindowPlacementHelper.DefaultWindowSize.Height);

		bounds.Center
			.Should()
			.Be(owner.Screens!.Primary!.WorkingArea.Center);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the window opens the saved tabs and selects the saved one.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Opens_The_Saved_Tabs()
	{
		// Arrange
		NotepadWindow? window = null;

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			NotepadViewSettings settings = new()
			{
				SelectedTabFileName = "a.txt",
				Tabs =
				[
					new()
					{
						EditorState = null,
						FileName = "c.txt",
						Split = null
					},
					new()
					{
						EditorState = null,
						FileName = "a.txt",
						Split = null
					},
					new()
					{
						EditorState = null,
						FileName = "b.txt",
						Split = null
					}
				]
			};

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt", "c.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(viewModel);

			// Created on the call, as by the real factory, so the window binds to the tabs restored before it.
			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(_ => window = new NotepadWindow(viewModel));

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		object? selected = window!
			.Tabs
			.SelectedItem;

		// Closed before the assertions: a closed notepad takes its dialog host out of the list every headless test shares.
		window.Close();

		// Assert
		window.ViewModel.Tabs.Select(x => x.FileName)
			.Should()
			.Equal("c.txt", "a.txt", "b.txt");

		selected
			.Should()
			.BeSameAs(window.ViewModel.Tabs[1]);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the tabs of the window get their texts from the disk.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Reads_The_Texts_Of_The_Tabs()
	{
		// Arrange
		NotepadWindow? window = null;

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(_ => window = new NotepadWindow(viewModel));

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		string text = window!
			.ViewModel
			.Tabs[0]
			.Editor
			.Document
			.Text;

		// Closed before the assertion: a closed notepad takes its dialog host out of the list every headless test shares.
		window.Close();

		// Assert
		text
			.Should()
			.Be("Text");
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the open notepad comes back from the taskbar instead of a second one.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Restores_The_Open_Notepad()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow notepad = new(viewModel)
		{
			WindowState = WindowState.Minimized
		};

		IViewFactory viewFactory = Substitute.For<IViewFactory>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepad]);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.AsImplementedInterfaces();

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		notepad.Show();

		// Act
		sut.ShowNotepadWindow();

		WindowState state = notepad.WindowState;

		// Closed before the assertions: a closed notepad takes its dialog host out of the list every headless test shares.
		notepad.Close();

		// Assert
		state
			.Should()
			.Be(WindowState.Normal);

		viewFactory
			.DidNotReceive()
			.CreateWindow<NotepadWindow>(Arg.Any<object[]>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the window opens in the saved state, a minimized one as a normal one.
	/// </summary>
	[AvaloniaTest]
	[TestCase(WindowShowState.Maximized, WindowState.Maximized)]
	[TestCase(WindowShowState.Minimized, WindowState.Normal)]
	public void ShowNotepadWindow_Restores_The_Saved_State(WindowShowState saved, WindowState expected)
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			NotepadWindowSettings settings = new()
			{
				IsTopmost = false,
				Size = new(500, 400),
				WindowState = saved,
				X = 30,
				Y = 40
			};

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.Read<NotepadWindowSettings>(Arg.Any<string>())
				.Returns(settings);

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		sut.ShowNotepadWindow();

		WindowState state = window.WindowState;

		// Closed before the assertion: a closed notepad takes its dialog host out of the list every headless test shares.
		window.Close();

		// Assert
		state
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: closing the window saves its position, size, state and topmost flag.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Saves_The_Placement_When_The_Window_Closes()
	{
		// Arrange
		NotepadWindowSettings? captured = null;

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<NotepadWindowSettings>(),
					Arg.Any<string>()))
				.Do(call => captured = call.Arg<NotepadWindowSettings>());

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		sut.ShowNotepadWindow();

		window.Height = 400.0;

		window.Position = new PixelPoint(30, 40);

		window.Topmost = true;

		window.Width = 500.0;

		// Act
		window.Close();

		// Assert
		captured
			.Should()
			.BeEquivalentTo(new NotepadWindowSettings
			{
				IsTopmost = true,
				Size = new(500, 400),
				WindowState = WindowShowState.Normal,
				X = 30,
				Y = 40
			});
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: a window whose first close is put off saves its settings once, as that
	/// close begins.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Saves_The_Settings_Once_When_A_Close_Is_Put_Off()
	{
		// Arrange
		bool isClosePutOff = true;

		IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);

			builder.RegisterInstance(windowSettings);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		sut.ShowNotepadWindow();

		// Something else puts the first close off, as a question about unsaved changes would.
		window.Closing += (_, e) => e.Cancel = isClosePutOff;

		window.Close();

		isClosePutOff = false;

		// Act
		window.Close();

		// Assert
		windowSettings
			.Received(1)
			.Write(Arg.Any<NotepadWindowSettings>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: the window saves its settings when it closes.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Saves_The_Settings_When_The_Window_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		sut.ShowNotepadWindow();

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Any<NotepadWindowSettings>(),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowNotepadWindow" />: a maximized window is saved as maximized when it closes.
	/// </summary>
	[AvaloniaTest]
	public void ShowNotepadWindow_Saves_The_State_Of_A_Maximized_Window_When_It_Closes()
	{
		// Arrange
		IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadViewModel viewModel = viewModelMock.Create<NotepadViewModel>();

		NotepadWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NotepadViewModel>()
				.Returns(window.ViewModel);

			viewFactory
				.CreateWindow<NotepadWindow>(Arg.Any<object[]>())
				.Returns(window);

			windowFinder
				.FindMainWindow()
				.Returns(new Window());

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		sut.ShowNotepadWindow();

		window.WindowState = WindowState.Maximized;

		// Act
		window.Close();

		// Assert
		jsonFileStore.Received(1).Write(
			Arg.Is<NotepadWindowSettings>(x => x.WindowState == WindowShowState.Maximized),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ViewLauncher.ShowStartupErrorAsync" />: a topmost notice names the database file, and the report ends
	/// when the notice is closed.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowStartupErrorAsync_Shows_A_Topmost_Notice_Until_It_Is_Closed()
	{
		// Arrange
		string databaseFilePath = TestPath.Combine("Database", "DataOrganizer.sqlite");

		using AutoMock viewModelMock = AutoMock.GetLoose();

		NoticeViewModel viewModel = viewModelMock.Create<NoticeViewModel>();

		NoticeWindow window = new(viewModel);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<NoticeViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<NoticeWindow>(Arg.Any<object[]>())
				.Returns(window);

			builder.RegisterInstance(viewFactory);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		// Act
		Task report = sut.ShowStartupErrorAsync(databaseFilePath);

		bool isWaiting = !report.IsCompleted;

		window.Close();

		await report;

		// Assert
		isWaiting
			.Should()
			.BeTrue();

		viewModel.FilePath
			.Should()
			.Be(databaseFilePath);

		viewModel.IsTopmost
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToContentSearch" />: the favorites window gives way to an editor whose search box holds
	/// the text and has the focus.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToContentSearch_Shows_The_Search_In_A_New_Editor()
	{
		// Arrange
		bool isClosed = false;

		EditorWindow? editorWindow = null;

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesWindow window = windowMock.Create<FavoritesWindow>(TypedParameter.From(windowMock.Create<FavoritesViewModel>()));

		window.Closed += (_, _) => isClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel editorViewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(editorViewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(editorViewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			windowFinder
				.FindMainWindow()
				.Returns(window);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		window.Show();

		// Act
		sut.SwitchToContentSearch("text");

		Dispatcher
			.UIThread
			.RunJobs();

		EditorWindow shownWindow = editorWindow!;

		TextBox searchBox = shownWindow
			.GetVisualDescendants()
			.OfType<ContentSearchView>()
			.Single()
			.ContentSearchInput;

		bool isFocused = searchBox.IsFocused;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		shownWindow.Close();

		// Assert
		isClosed
			.Should()
			.BeTrue();

		isFocused
			.Should()
			.BeTrue();

		searchBox.Text
			.Should()
			.Be("text");
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToEditor" />: the switch closes the favorites without asking for the
	/// exit of the application.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToEditor_Keeps_The_Application_Running()
	{
		// Arrange
		EditorWindow? editorWindow = null;

		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			EditorViewModel editorViewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(editorViewModel));

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(editorViewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			windowFinder
				.FindMainWindow()
				.Returns(favoritesWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		_ = sut.CreateFavoritesWindow();

		// Act
		sut.SwitchToEditor();

		ExitAppMessage? sentOnSwitch = sent;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares. Its own close
		// asks for the exit.
		editorWindow!.Close();

		// Assert
		sentOnSwitch
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToEditor" />: the switch saves the category chosen in the popup,
	/// fixed or not, and keeps the favorite selected in each category.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToEditor_Saves_The_Chosen_Category([Values] bool isPopupFixed)
	{
		// Arrange
		FavoriteCategory[] categories = [.. FavoriteFactory.CreateFavoriteCategories(2)];

		FavoriteSelection[] pairs = [.. FavoriteFactory.CreateFavoriteSelections(2)];

		EditorWindow? editorWindow = null;

		Guid savedCategoryId = default;

		FavoriteSelection[] savedPairs = [];

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			EditorViewModel editorViewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(editorViewModel));

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			// The settings are cleared once written, so they are read at the write.
			jsonFileStore
				.When(x => x.Write(
					Arg.Any<FavoritesViewSettings>(),
					Arg.Any<string>()))
				.Do(call =>
				{
					FavoritesViewSettings settings = call.Arg<FavoritesViewSettings>();

					savedCategoryId = settings.SelectedCategoryId;

					savedPairs = [.. settings.SelectedPairs];
				});

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(editorViewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			windowFinder
				.FindMainWindow()
				.Returns(favoritesWindow);

			builder.RegisterInstance(jsonFileStore);

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		window
			.ViewModel
			.FavoritesSettings
			.Categories
			.AddRange(categories);

		window
			.ViewModel
			.FavoritesSettings
			.SelectedPairs
			.AddRange(pairs);

		window.ViewModel.IsPopupFixed = isPopupFixed;

		window
			.ViewModel
			.ShowFavorites();

		SelectedFavoritesViewModel favorites = window
			.ViewModel
			.SelectedFavorites!;

		// The stored selection comes back through the dispatcher before the choice.
		Dispatcher
			.UIThread
			.RunJobs();

		favorites.SelectedCategory = categories[1];

		// Act
		sut.SwitchToEditor();

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		editorWindow!.Close();

		// Assert
		savedCategoryId
			.Should()
			.Be(categories[1].Id);

		savedPairs
			.Should()
			.Equal(pairs);
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToEditor" />: the switch saves the copy history with the item chosen
	/// in its list.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToEditor_Saves_The_Chosen_Copy_History_Item()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(2)];

		EditorWindow? editorWindow = null;

		Guid savedItemId = default;

		// The favorites live as long as the test, as the window saves them when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<CopyHistoryViewSettings>(),
					Arg.Any<string>()))
				.Do(call => savedItemId = call.Arg<CopyHistoryViewSettings>().SelectedItemId);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.AddRange(files);

			FavoritesViewModel viewModel = windowMock.Create<FavoritesViewModel>();

			FavoritesWindow favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(viewModel));

			EditorViewModel editorViewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(editorViewModel));

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(editorViewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			windowFinder
				.FindMainWindow()
				.Returns(favoritesWindow);

			builder.RegisterInstance<ICopyHistoryStore>(windowMock.Create<CopyHistory>());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		FavoritesWindow window = sut.CreateFavoritesWindow();

		CopyHistory copyHistory = windowMock.Create<CopyHistory>();

		copyHistory.Add(files[1], showAtOnce: false);

		copyHistory.Add(files[0], showAtOnce: false);

		CopyHistoryViewModel copyHistoryList = windowMock.Create<CopyHistoryViewModel>();

		// The stored selection comes back through the dispatcher before the choice.
		Dispatcher
			.UIThread
			.RunJobs();

		copyHistoryList.SelectedItem = files[1];

		// Act
		sut.SwitchToEditor();

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		editorWindow!.Close();

		// Assert
		savedItemId
			.Should()
			.Be(files[1].Id);
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToEditor" />: the favorites window gives way to an editor that shows the object.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToEditor_Shows_The_Object_In_A_New_Editor()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		file.Parent = folder;

		folder
			.Children
			.Add(file);

		bool isClosed = false;

		EditorWindow? editorWindow = null;

		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		windowMock
			.Create<ISessionHierarchy>()
			.Hierarchy
			.Add(folder);

		FavoritesWindow window = windowMock.Create<FavoritesWindow>(TypedParameter.From(windowMock.Create<FavoritesViewModel>()));

		window.Closed += (_, _) => isClosed = true;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel editorViewModel = windowMock.Create<EditorViewModel>();

			editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(editorViewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(editorViewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			windowFinder
				.FindMainWindow()
				.Returns(window);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		window.Show();

		// Act
		sut.SwitchToEditor(file.Id);

		bool isEditorShown = editorWindow!.IsVisible;

		bool isFolderExpanded = windowMock
			.Create<ISessionTreeState>()
			.IsExpanded(folder.Id);

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		editorWindow.Close();

		// Assert
		isClosed
			.Should()
			.BeTrue();

		isEditorShown
			.Should()
			.BeTrue();

		isFolderExpanded
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToFavorites" />: the editor window gives way to the favorites window.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToFavorites_Closes_The_Editor_And_Shows_The_Favorites()
	{
		// Arrange
		bool isEditorClosed = false;

		FavoritesWindow? favoritesWindow = null;

		// The windows live as long as the test, as they save their view models when they close.
		using AutoMock windowMock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			FavoritesViewModel favoritesViewModel = windowMock.Create<FavoritesViewModel>();

			favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(favoritesViewModel));

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			editorWindow.Closed += (_, _) => isEditorClosed = true;

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(favoritesViewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			windowFinder
				.FindMainWindow()
				.Returns(editorWindow);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		sut
			.CreateEditorWindow()
			.Show();

		// Act
		sut.SwitchToFavorites();

		bool isFavoritesShown = favoritesWindow!.IsVisible;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		favoritesWindow.Close();

		// Assert
		isEditorClosed
			.Should()
			.BeTrue();

		isFavoritesShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToFavorites" />: the switch closes the editor without asking for the
	/// exit of the application.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToFavorites_Keeps_The_Application_Running()
	{
		// Arrange
		FavoritesWindow? favoritesWindow = null;

		IMessenger messenger = new StrongReferenceMessenger();

		ExitAppMessage? sent = null;

		messenger.Register<ExitAppMessage>(this, (_, message) => sent = message);

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			FavoritesViewModel favoritesViewModel = windowMock.Create<FavoritesViewModel>();

			favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(favoritesViewModel));

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(favoritesViewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			windowFinder
				.FindMainWindow()
				.Returns(editorWindow);

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		_ = sut.CreateEditorWindow();

		// Act
		sut.SwitchToFavorites();

		ExitAppMessage? sentOnSwitch = sent;

		// Closed before the assertions: its dialog host would stay in the list every headless test shares. Its own close
		// asks for the exit.
		favoritesWindow!.Close();

		// Assert
		sentOnSwitch
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="ViewLauncher.SwitchToFavorites" />: the switch saves the copy history with the item chosen
	/// in its list.
	/// </summary>
	[AvaloniaTest]
	public void SwitchToFavorites_Saves_The_Chosen_Copy_History_Item()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(2)];

		FavoritesWindow? favoritesWindow = null;

		Guid savedItemId = default;

		// The editor lives as long as the test, as the window saves it when it closes.
		using AutoMock windowMock = AutoMock.GetLoose(builder =>
		{
			IJsonFileStore jsonFileStore = Substitute.For<IJsonFileStore>();

			jsonFileStore
				.When(x => x.Write(
					Arg.Any<CopyHistoryViewSettings>(),
					Arg.Any<string>()))
				.Do(call => savedItemId = call.Arg<CopyHistoryViewSettings>().SelectedItemId);

			builder.RegisterInstance(jsonFileStore);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WindowSettingsStore>()
				.As<IWindowSettingsStore>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			windowMock
				.Create<ISessionHierarchy>()
				.Hierarchy
				.AddRange(files);

			EditorViewModel viewModel = windowMock.Create<EditorViewModel>();

			EditorWindow editorWindow = windowMock.Create<EditorWindow>(TypedParameter.From(viewModel));

			FavoritesViewModel favoritesViewModel = windowMock.Create<FavoritesViewModel>();

			favoritesWindow = windowMock.Create<FavoritesWindow>(TypedParameter.From(favoritesViewModel));

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateWindow<EditorWindow>(Arg.Any<object[]>())
				.Returns(editorWindow);

			viewFactory
				.CreateViewModel<FavoritesViewModel>()
				.Returns(favoritesViewModel);

			viewFactory
				.CreateWindow<FavoritesWindow>(Arg.Any<object[]>())
				.Returns(favoritesWindow);

			windowFinder
				.FindMainWindow()
				.Returns(editorWindow);

			builder.RegisterInstance<ICopyHistoryStore>(windowMock.Create<CopyHistory>());

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(windowFinder);
		});

		ViewLauncher sut = mock.Create<ViewLauncher>();

		EditorWindow window = sut.CreateEditorWindow();

		CopyHistory copyHistory = windowMock.Create<CopyHistory>();

		copyHistory.Add(files[1], showAtOnce: false);

		copyHistory.Add(files[0], showAtOnce: false);

		CopyHistoryViewModel copyHistoryList = windowMock.Create<CopyHistoryViewModel>();

		// The stored selection comes back through the dispatcher before the choice.
		Dispatcher
			.UIThread
			.RunJobs();

		copyHistoryList.SelectedItem = files[1];

		// Act
		sut.SwitchToFavorites();

		// Closed before the assertions: its dialog host would stay in the list every headless test shares.
		favoritesWindow!.Close();

		// Assert
		savedItemId
			.Should()
			.Be(files[1].Id);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the button of a window that closes the window when clicked.
	/// </summary>
	private static Button FindCloseButton(Window window)
	{
		return window
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(x => Interaction
				.GetBehaviors(x)
				.OfType<EventTriggerBehavior>()
				.Any(y => y.Actions is { } actions && actions.OfType<CloseWindowAction>().Any()));
	}

	/// <summary>
	/// Returns the item of the side menu of an editor window that closes the window when clicked; <paramref name="asksFirst" />
	/// picks the one that runs a command before.
	/// </summary>
	private static FlyoutButton FindMenuItemThatClosesTheWindow(EditorWindow window, bool asksFirst)
	{
		NavigationDrawer drawer = window
			.GetLogicalDescendants()
			.OfType<NavigationDrawer>()
			.Single();

		return ((Panel)drawer.LeftDrawerContent!).Children
			.OfType<FlyoutButton>()
			.Single(x => Interaction
				.GetBehaviors(x)
				.OfType<EventTriggerBehavior>()
				.Any(y => y.Actions is { } actions
					&& actions.OfType<CloseWindowAction>().Any()
					&& actions.OfType<InvokeCommandAction>().Any() == asksFirst));
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// A selection of an object the editor saves.
	/// </summary>
	private sealed record SavedSelection
	{
		#region Properties
		/// <summary>
		/// Identifier of the object.
		/// </summary>
		public required Guid Id { get; init; }

		/// <summary>
		/// Whether the window of the editor had loaded when the selection was saved.
		/// </summary>
		public required bool IsLoaded { get; init; }

		/// <summary>
		/// Whether the object is saved as selected.
		/// </summary>
		public required bool IsSelected { get; init; }
		#endregion
	}
	#endregion
}
