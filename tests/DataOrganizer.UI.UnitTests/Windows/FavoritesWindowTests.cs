using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactions.Custom;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Favorites.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Interfaces;
using DataOrganizer.UI.Services.Dialogs;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Views;
using DataOrganizer.UI.Windows;
using DataOrganizer.Workflows.AppLifecycle.Services;
using DialogHostAvalonia;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Windows;

/// <summary>
/// Tests of <see cref="FavoritesWindow" /> type.
/// </summary>
[TestFixture]
internal sealed class FavoritesWindowTests
{
	#region Methods
	/// <summary>
	/// <see cref="ViewModelBase.ShowNotepadCommand" />: a click on the notepad button of the header opens the notepad for
	/// the window.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Notepad_Button_Shows_The_Notepad()
	{
		// Arrange
		ISecondaryWindowLauncher secondaryWindowLauncher = Substitute.For<ISecondaryWindowLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(secondaryWindowLauncher);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesWindow sut = new(mock.Create<FavoritesViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.NotepadButton);

		// Act
		sut.Click(point);

		// Assert
		secondaryWindowLauncher
			.Received(1)
			.ShowNotepadWindow();
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: a dialog in the open popup ends without an answer when the window closes.
	/// </summary>
	[AvaloniaTest]
	public void Close_Ends_The_Dialog_In_The_Popup()
	{
		// Arrange
		List<Window> windows = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The closer looks for the host among the windows of the application, which the headless one does not list.
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns(windows);

			app.ApplicationLifetime = lifetime;

			builder
				.RegisterInstance(app)
				.As<Application>();

			builder
				.RegisterType<DesktopAccessor>()
				.As<IDialogHostFinder>();

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow sut = new(viewModel);

		windows.Add(sut);

		sut.Show();

		viewModel.ShowFavorites();

		Dispatcher
			.UIThread
			.RunJobs();

		Task dialogClosed = DialogHost.Show(new TextBlock(), sut.MainDialogHost);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Close();

		// Assert
		dialogClosed.IsCompleted
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: the button that would switch the content of the popup is disabled while a dialog is open
	/// over it, and comes back once the dialog has closed.
	/// </summary>
	[AvaloniaTest]
	public void Dialog_In_The_Popup_Disables_The_Button_Of_The_Other_Content([Values] bool isHistoryShown)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<CopyHistory>()
				.As<ICopyHistory>();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		IRelayCommand shown = isHistoryShown ? viewModel.ShowCopyHistoryCommand : viewModel.ShowFavoritesCommand;

		IRelayCommand other = isHistoryShown ? viewModel.ShowFavoritesCommand : viewModel.ShowCopyHistoryCommand;

		shown.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = sut
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(x => x.Command == other);

		// Act
		_ = DialogHost.Show(new TextBlock(), sut.MainDialogHost);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isEnabledUnderDialog = button.IsEffectivelyEnabled;

		sut
			.MainDialogHost
			.CurrentSession!
			.Close();

		bool isEnabledAfterDialog = button.IsEffectivelyEnabled;

		// Assert
		isEnabledUnderDialog
			.Should()
			.BeFalse();

		isEnabledAfterDialog
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the rows of the list that the popup shows bind without an error
	/// while the favorites window closes.
	/// </summary>
	[AvaloniaTest]
	[TestCase(FavoritesPopupContentKind.CopyHistory)]
	[TestCase(FavoritesPopupContentKind.Favorites)]
	public void Dispose_Binds_The_Shown_List_Without_An_Error(FavoritesPopupContentKind shown)
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		first.IsFavorite = true;

		second.IsFavorite = true;

		RecordingBindingLogSink log = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([first.Id, second.Id]));

			session
				.Hierarchy
				.AddRange([first, second]);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			// The choice of the category and of the favorite is posted to the UI thread.
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		// The favorites show the files of the category chosen before.
		viewModel.FavoritesSettings.SelectedCategoryId = viewModel
			.FavoritesSettings
			.Categories
			.Single()
			.Id;

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel.PopupContent = shown;

		viewModel.IsPopupOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		int shownFiles = sut
			.GetLogicalDescendants()
			.OfType<Control>()
			.Where(static x => x is CopyHistoryView or SelectedFavoritesView)
			.SelectMany(static x => x.GetVisualDescendants())
			.OfType<ListBoxItem>()
			.Count(static x => x.DataContext is FileDto);

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			viewModel.Dispose();

			Dispatcher
				.UIThread
				.RunJobs();
		}
		finally
		{
			Logger.Sink = previous;
		}

		// Assert
		shownFiles
			.Should()
			.BePositive();

		log.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: a double click on the fix switch stays there and does not reach the header, whose
	/// double click switches to the editor.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Fix_Switch_Leaves_The_Editor_Alone()
	{
		// Arrange
		IMainWindowLauncher mainWindowLauncher = Substitute.For<IMainWindowLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(mainWindowLauncher);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesWindow sut = new(mock.Create<FavoritesViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.FixSwitch);

		// Act
		sut.Click(point);

		sut.Click(point);

		// Assert
		mainWindowLauncher
			.DidNotReceiveWithAnyArgs()
			.SwitchToEditor();
	}

	/// <summary>
	/// <see cref="FavoritesViewModel.ShowEditorCommand" />: a double click on the header switches to the editor.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Header_Switches_To_The_Editor()
	{
		// Arrange
		IMainWindowLauncher mainWindowLauncher = Substitute.For<IMainWindowLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(mainWindowLauncher);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesWindow sut = new(mock.Create<FavoritesViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TextBlock title = sut
			.GetLogicalDescendants()
			.OfType<TextBlock>()
			.First(x => x.Text == AppInfo.AppDisplayName);

		Point point = sut.CenterOf(title);

		// Act
		sut.Click(point);

		sut.Click(point);

		// Assert
		mainWindowLauncher
			.Received(1)
			.SwitchToEditor(default);
	}

	/// <summary>
	/// <see cref="ViewModelBase.CenterNotepadCommand" />: a double click on the notepad button of the header brings the
	/// notepad to the screen of the window.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Notepad_Button_Centers_The_Notepad()
	{
		// Arrange
		ISecondaryWindowLauncher secondaryWindowLauncher = Substitute.For<ISecondaryWindowLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(secondaryWindowLauncher);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesWindow sut = new(mock.Create<FavoritesViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.NotepadButton);

		// Act
		sut.Click(point);

		sut.Click(point);

		// Assert
		secondaryWindowLauncher
			.Received(1)
			.CenterNotepadWindow();
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: a double click on the notepad button stays there and does not reach the header,
	/// whose double click switches to the editor.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Notepad_Button_Leaves_The_Editor_Alone()
	{
		// Arrange
		IMainWindowLauncher mainWindowLauncher = Substitute.For<IMainWindowLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(mainWindowLauncher);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesWindow sut = new(mock.Create<FavoritesViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.NotepadButton);

		// Act
		sut.Click(point);

		sut.Click(point);

		// Assert
		mainWindowLauncher
			.DidNotReceiveWithAnyArgs()
			.SwitchToEditor();
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: a popup open over the inactive window closes once the pointer has left the window,
	/// unless a dialog in it waits for an answer.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_The_Inactive_Window_Closes_A_Popup_Without_A_Dialog([Values] bool isDialogOpen)
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Popup popup = sut
			.MainDialogHost
			.FindLogicalAncestorOfType<Popup>()!;

		ClosePopupOnPointerLeaveBehavior behavior = Interaction
			.GetBehaviors(popup)
			.OfType<ClosePopupOnPointerLeaveBehavior>()
			.Single();

		behavior.RunTimer = time.Run;

		HeadlessWindow.Deactivate(sut);

		viewModel.ShowFavorites();

		if (isDialogOpen)
		{
			_ = DialogHost.Show(new TextBlock(), sut.MainDialogHost);
		}

		sut.MouseMove(new(5.0, 5.0));

		// Act
		sut.MouseMove(new(-5.0, -5.0));

		time.Advance(TimeSpan.FromSeconds(1.0));

		// Assert
		viewModel.IsPopupOpen
			.Should()
			.Be(isDialogOpen);
	}

	/// <summary>
	/// <see cref="FavoritesViewModel.PopupContent" />: the rows of the list that leaves the popup bind without an error.
	/// </summary>
	[AvaloniaTest]
	[TestCase(FavoritesPopupContentKind.CopyHistory, FavoritesPopupContentKind.Favorites)]
	[TestCase(FavoritesPopupContentKind.CopyHistory, FavoritesPopupContentKind.None)]
	[TestCase(FavoritesPopupContentKind.Favorites, FavoritesPopupContentKind.CopyHistory)]
	[TestCase(FavoritesPopupContentKind.Favorites, FavoritesPopupContentKind.None)]
	public void PopupContent_Change_Binds_The_Leaving_List_Without_An_Error(FavoritesPopupContentKind shown, FavoritesPopupContentKind next)
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		first.IsFavorite = true;

		second.IsFavorite = true;

		RecordingBindingLogSink log = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([first.Id, second.Id]));

			session
				.Hierarchy
				.AddRange([first, second]);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			// The choice of the category and of the favorite is posted to the UI thread.
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		// The favorites show the files of the category chosen before.
		viewModel.FavoritesSettings.SelectedCategoryId = viewModel
			.FavoritesSettings
			.Categories
			.Single()
			.Id;

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel.PopupContent = shown;

		viewModel.IsPopupOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		int shownFiles = sut
			.GetLogicalDescendants()
			.OfType<Control>()
			.Where(static x => x is CopyHistoryView or SelectedFavoritesView)
			.SelectMany(static x => x.GetVisualDescendants())
			.OfType<ListBoxItem>()
			.Count(static x => x.DataContext is FileDto);

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			viewModel.PopupContent = next;

			Dispatcher
				.UIThread
				.RunJobs();
		}
		finally
		{
			Logger.Sink = previous;
		}

		// Assert
		shownFiles
			.Should()
			.BePositive();

		log.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="FavoritesViewModel.PopupContent" />: the open menu of a category of the favorites that leave the popup
	/// binds without an error.
	/// </summary>
	[AvaloniaTest]
	public void PopupContent_Change_Binds_The_Open_Menu_Of_A_Leaving_Category_Without_An_Error()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		file.IsFavorite = true;

		RecordingBindingLogSink log = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session
				.Hierarchy
				.Add(file);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel.ShowFavorites();

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = sut
			.GetLogicalDescendants()
			.OfType<SelectedFavoritesView>()
			.Single()
			.GetVisualDescendants()
			.OfType<Grid>()
			.First(static x => x.DataContext is FavoriteCategory && x.ContextFlyout is not null);

		row
			.ContextFlyout!
			.ShowAt(row);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isMenuOpen = row
			.ContextFlyout
			.IsOpen;

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			viewModel.PopupContent = FavoritesPopupContentKind.None;

			Dispatcher
				.UIThread
				.RunJobs();
		}
		finally
		{
			Logger.Sink = previous;
		}

		// Assert
		isMenuOpen
			.Should()
			.BeTrue();

		log.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: a press beside a dialog in the popup does not reach the frame that moves the window,
	/// as the move would take the release that closes the dialog.
	/// </summary>
	[AvaloniaTest]
	public void Press_Beside_A_Dialog_Does_Not_Reach_The_Frame_That_Moves_The_Window()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		// Gives the popup its default size.
		viewModel.Initialize(windowSettings: null, new());

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		viewModel.ShowFavorites();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = DialogHost.Show(new TextBlock(), sut.MainDialogHost);

		Dispatcher
			.UIThread
			.RunJobs();

		Rectangle cover = sut
			.MainDialogHost
			.GetVisualDescendants()
			.OfType<Rectangle>()
			.Single(static x => x.Name == DialogHost.ContentCoverName);

		Border frame = sut
			.GetLogicalDescendants()
			.OfType<Border>()
			.Single(static x => Interaction
				.GetBehaviors(x)
				.OfType<WindowDragMoveBehavior>()
				.Any());

		int coverPresses = 0;

		int framePresses = 0;

		cover.PointerPressed += (_, _) => coverPresses++;

		frame.PointerPressed += (_, _) => framePresses++;

		// The corner of the cover: the dialog lies in its middle.
		Point point = cover.TranslatePoint(new(2.0, 2.0), sut) ?? default;

		// Act
		sut.MouseDown(point, MouseButton.Left);

		// Assert
		coverPresses
			.Should()
			.Be(1);

		framePresses
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="FavoritesWindow" />: a press inside the popup open over the inactive window activates the window, so the
	/// keys reach it.
	/// </summary>
	[AvaloniaTest]
	public void Press_Inside_The_Popup_Activates_The_Window()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		// Gives the popup its default size.
		viewModel.Initialize(windowSettings: null, new());

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		HeadlessWindow.Deactivate(sut);

		viewModel.ShowFavorites();

		Dispatcher
			.UIThread
			.RunJobs();

		// The corner of the popup: its middle lies beyond the edge of the small window.
		Point point = sut.MainDialogHost.TranslatePoint(new(2.0, 2.0), sut) ?? default;

		// Act
		sut.Click(point);

		// Assert
		sut.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="FavoritesViewModel.ShowCopyHistoryCommand" />: the popup shows the list of the copy history that the
	/// window made and not the favorites.
	/// </summary>
	[AvaloniaTest]
	public void ShowCopyHistoryCommand_Shows_The_List_Of_The_Window()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		object?[] shown =
		[
			.. sut
				.GetLogicalDescendants()
				.OfType<Control>()
				.Where(x => x is CopyHistoryView or SelectedFavoritesView)
				.Select(x => x.DataContext)
		];

		CopyHistoryViewModel? list = viewModel.CopyHistoryList;

		// Assert
		shown
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.NotBeNull()
			.And
			.BeSameAs(list);
	}

	/// <summary>
	/// <see cref="FavoritesViewModel.ShowFavorites" />: the popup shows the favorites that the window made.
	/// </summary>
	[AvaloniaTest]
	public void ShowFavorites_Shows_The_Favorites_Of_The_Window()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.ShowFavorites();

		Dispatcher
			.UIThread
			.RunJobs();

		object? shown = sut
			.GetLogicalDescendants()
			.OfType<SelectedFavoritesView>()
			.Single()
			.DataContext;

		SelectedFavoritesViewModel? favorites = viewModel.SelectedFavorites;

		// Assert
		shown
			.Should()
			.NotBeNull()
			.And
			.BeSameAs(favorites);
	}
	#endregion
}
