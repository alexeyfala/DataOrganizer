using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit.Editing;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.Templates;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Views;
using DataOrganizer.UI.Windows;
using Material.Icons;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Windows;

/// <summary>
/// Tests of <see cref="NotepadWindow" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadWindowTests
{
	#region Data
	/// <summary>
	/// Time longer than the pause before the first focus of the text of a tab.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: a click on a tab from the text of another one gives the focus to its
	/// text.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_A_Tab_Gives_The_Focus_To_Its_Text()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateUserControl<NotepadTabView>(Arg.Any<object[]>())
				.Returns(x =>
				{
					NotepadTabView view = new((NotepadTabViewModel)x.Arg<object[]>()[0]);

					view.Editor.RunOnce = (action, delay) => time.CreateTimer(_ => action(), null, delay, Timeout.InfiniteTimeSpan);

					return view;
				});

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application adds the template once its services are built, which the tests do without.
		sut
			.DataTemplates
			.Add(mock.Create<DocumentTabTemplate>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TextArea secondText = GetShownTextArea(sut);

		sut.ViewModel.SelectedTab = sut
			.ViewModel
			.Tabs[0];

		Dispatcher
			.UIThread
			.RunJobs();

		// The first focus of both editors comes after a pause, which runs out here, so that it cannot come later.
		time.RunJobsFor(PastThePause);

		Point point = sut.CenterOf(sut.Tabs.GetHeaderText(sut.ViewModel.Tabs[1].Name));

		// Act
		sut.Click(point, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		secondText.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: a click on a tab selects its tab in the view model.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_A_Tab_Selects_It()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.Tabs.GetHeaderText(sut.ViewModel.Tabs[0].Name));

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		sut.ViewModel.SelectedTab
			.Should()
			.BeSameAs(sut.ViewModel.Tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: closing every tab from the menu of a tab asks once for all the
	/// tabs with text.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_Close_All_Tabs_Asks_Once_For_The_Tabs_With_Text()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.ViewModel.Tabs[0].Editor.Document.AsTextDocument().Text = "First";

		sut.ViewModel.Tabs[1].Editor.Document.AsTextDocument().Text = "Second";

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut.Click(sut.CenterOf(sut.Tabs.GetHeaderText(sut.ViewModel.Tabs[0].Name)), MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		FlyoutButton item = sut
			.GetVisualDescendants()
			.OfType<FlyoutButton>()
			.Single(x => x.Icon == MaterialIconKind.CloseBoxMultiple);

		Point point = sut.CenterOf(item);

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Is(DialogHostIdentifiers.Notepad));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: a click on the add button opens a new tab and selects it.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Add_Button_Adds_A_Selected_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.Tabs.GetAddButton());

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		sut.Tabs.ItemCount
			.Should()
			.Be(2);

		sut.Tabs.SelectedItem
			.Should()
			.BeSameAs(sut.ViewModel.Tabs[1]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a click on the close button of a tab closes the tab.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Close_Button_Closes_The_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel second = sut
			.ViewModel
			.Tabs[1];

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.Tabs.GetCloseButton(0));

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		sut.ViewModel.Tabs
			.Should()
			.Equal(second);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: the view of a closed tab leaves the cache once another tab has
	/// taken its place.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Close_Button_Forgets_The_View_Once_Another_Tab_Is_Selected()
	{
		// Arrange
		IDataTemplate template = Substitute.For<IDataTemplate, IViewCache>();

		template
			.Match(Arg.Any<object?>())
			.Returns(x => x.Arg<object?>() is NotepadTabViewModel);

		template
			.Build(Arg.Any<object?>())
			.Returns(_ => new Border());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application keeps the template among its own, which the tests do without.
		sut
			.DataTemplates
			.Add(template);

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		NotepadTabViewModel closed = sut
			.ViewModel
			.Tabs[1];

		object? selected = null;

		((IViewCache)template)
			.When(x => x.Remove(closed))
			.Do(_ => selected = sut.Tabs.SelectedItem);

		Point point = sut.CenterOf(sut.Tabs.GetCloseButton(1));

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		selected
			.Should()
			.BeSameAs(sut.ViewModel.Tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.ActivateMainWindowCommand" />: a click on the home button of the title bar activates
	/// the main window.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Home_Button_Activates_The_Main_Window()
	{
		// Arrange
		IMainWindowActivator mainWindowActivator = Substitute.For<IMainWindowActivator>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(mainWindowActivator);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.HomeButton);

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		mainWindowActivator
			.Received(1)
			.ActivateMainWindow();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.RenameTabCommand" />: the rename item of the menu of a tab renames that tab.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Rename_Menu_Item_Renames_Its_Tab()
	{
		// Arrange
		INotepadTexts texts = Substitute.For<INotepadTexts>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestKeyValueInputAsync(
					Arg.Any<KeyValueInputParameters>())
				.Returns(new KeyValueInput
				{
					Key = "Notes"
				});

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(texts);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut.Click(sut.CenterOf(sut.Tabs.GetHeaderText(sut.ViewModel.Tabs[0].Name)), MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		FlyoutButton item = sut
			.GetVisualDescendants()
			.OfType<FlyoutButton>()
			.Single(x => x.Icon == MaterialIconKind.FormTextbox);

		Point point = sut.CenterOf(item);

		// Act
		sut.Click(point, MouseButton.Left);

		// Assert
		texts
			.Received(1)
			.Rename(sut.ViewModel.Tabs[0], "Notes");
	}

	/// <summary>
	/// <see cref="NotepadWindow" />: the views of the tabs leave the cache when the window closes.
	/// </summary>
	[AvaloniaTest]
	public void Close_Forgets_The_Views_Of_The_Tabs()
	{
		// Arrange
		IDataTemplate template = Substitute.For<IDataTemplate, IViewCache>();

		template
			.Match(Arg.Any<object?>())
			.Returns(x => x.Arg<object?>() is NotepadTabViewModel);

		template
			.Build(Arg.Any<object?>())
			.Returns(_ => new Border());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application keeps the template among its own, which the tests do without.
		sut
			.DataTemplates
			.Add(template);

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		// Act
		sut.Close();

		// Assert
		((IViewCache)template)
			.Received(1)
			.Remove(sut.ViewModel.Tabs[0]);

		((IViewCache)template)
			.Received(1)
			.Remove(sut.ViewModel.Tabs[1]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.ShowContentSearchCommand" />: the keys leave the content search alone under a dialog of
	/// the notepad.
	/// </summary>
	[AvaloniaTest]
	public void Ctrl_Shift_F_Does_Nothing_Under_A_Dialog()
	{
		// Arrange
		StrongReferenceMessenger messenger = new();

		List<ShowContentSearchMessage> requests = [];

		messenger.Register<ShowContentSearchMessage>(this, (_, message) => requests.Add(message));

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.Show();

		sut
			.NotepadDialogHost
			.DialogContent = new TextBox();

		sut
			.NotepadDialogHost
			.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.PressContentSearchKeys();

		sut.Close();

		// Assert
		requests
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.ShowContentSearchCommand" />: the keys ask for the content search once, with the text
	/// selected inside one line of the shown tab.
	/// </summary>
	[TestCase(0, null, TestName = "{m}(No selection)")]
	[TestCase(5, "first", TestName = "{m}(One line)")]
	[TestCase(10, null, TestName = "{m}(Two lines)")]
	[AvaloniaTest]
	public void Ctrl_Shift_F_Shows_The_Content_Search_With_The_Selected_Text(int length, string? expected)
	{
		// Arrange
		List<ShowContentSearchMessage> requests = [];

		// The messenger of the application, through which the shown texts reply.
		WeakReferenceMessenger
			.Default
			.Register<ShowContentSearchMessage>(this, (_, message) => requests.Add(message));

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder.RegisterInstance<IMessenger>(WeakReferenceMessenger.Default);

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application adds the template once its services are built, which the tests do without.
		sut
			.DataTemplates
			.Add(mock.Create<DocumentTabTemplate>());

		sut.ViewModel.Tabs[0].Editor.Document.AsTextDocument().Text = "first\nsecond";

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.GetVisualDescendants()
			.OfType<NotepadTabView>()
			.Single()
			.Editor
			.Editor
			.PrimaryEditor
			.Select(0, length);

		// Act
		sut.PressContentSearchKeys();

		sut.Close();

		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Assert
		requests
			.Should()
			.Equal(new ShowContentSearchMessage(expected));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.PreviousTab" />: after the saved tabs open, Ctrl+Tab goes to the tab kept for the
	/// session.
	/// </summary>
	[AvaloniaTest]
	public void CtrlTab_After_The_Saved_Tabs_Open_Goes_To_The_Previous_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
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

			NotepadSessionState sessionState = new()
			{
				PreviousTabFileName = "b.txt"
			};

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt", "c.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance<INotepadSessionState>(sessionState);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel viewModel = mock.Create<NotepadViewModel>();

		// The tabs open before the window, as when the notepad opens.
		viewModel.LoadTabs();

		NotepadWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		sut.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		// Assert
		sut.ViewModel.SelectedTab
			.Should()
			.BeSameAs(sut.ViewModel.Tabs[2]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: Ctrl+Tab from the text of a tab gives the focus to the text of the tab
	/// it goes to.
	/// </summary>
	[AvaloniaTest]
	public void CtrlTab_Gives_The_Focus_To_The_Text_Of_The_Tab()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateUserControl<NotepadTabView>(Arg.Any<object[]>())
				.Returns(x =>
				{
					NotepadTabView view = new((NotepadTabViewModel)x.Arg<object[]>()[0]);

					view.Editor.RunOnce = (action, delay) => time.CreateTimer(_ => action(), null, delay, Timeout.InfiniteTimeSpan);

					return view;
				});

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application adds the template once its services are built, which the tests do without.
		sut
			.DataTemplates
			.Add(mock.Create<DocumentTabTemplate>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TextArea secondText = GetShownTextArea(sut);

		sut.ViewModel.SelectedTab = sut
			.ViewModel
			.Tabs[0];

		Dispatcher
			.UIThread
			.RunJobs();

		// The first focus of both editors comes after a pause, which runs out here, so that it cannot come later.
		time.RunJobsFor(PastThePause);

		// Act
		sut.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		sut.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.Control);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		secondText.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.OpenFolderCommand" />: a double click on the folder button of the title bar shows the
	/// folder of the notepad once, as a second call would open a second window of it.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Folder_Button_Shows_The_Folder_Of_The_Notepad_Once()
	{
		// Arrange
		string notepadFolder = TestPath.Combine("notepad");

		IDirectoryAccessor directoryAccessor = Substitute.For<IDirectoryAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(notepadFolder);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(directoryAccessor);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.FolderButton);

		// Act
		sut.Click(point, MouseButton.Left);

		sut.Click(point, MouseButton.Left);

		// Assert
		directoryAccessor
			.Received(1)
			.OpenDirectory(notepadFolder);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CenterMainWindowCommand" />: a double click on the home button of the title bar brings
	/// the main window to the screen of the notepad.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_The_Home_Button_Centers_The_Main_Window()
	{
		// Arrange
		IMainWindowActivator mainWindowActivator = Substitute.For<IMainWindowActivator>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(mainWindowActivator);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Point point = sut.CenterOf(sut.HomeButton);

		// Act
		sut.Click(point, MouseButton.Left);

		sut.Click(point, MouseButton.Left);

		// Assert
		mainWindowActivator
			.Received(1)
			.CenterMainWindow();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.Tabs" />: a tab dragged past its neighbour keeps the views of both tabs.
	/// </summary>
	[AvaloniaTest]
	public void Drag_Of_A_Tab_Keeps_The_Views_Of_The_Tabs()
	{
		// Arrange
		IDataTemplate template = Substitute.For<IDataTemplate, IViewCache>();

		template
			.Match(Arg.Any<object?>())
			.Returns(x => x.Arg<object?>() is NotepadTabViewModel);

		template
			.Build(Arg.Any<object?>())
			.Returns(_ => new Border());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application keeps the template among its own, which the tests do without.
		sut
			.DataTemplates
			.Add(template);

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		NotepadTabViewModel[] tabs = [.. sut.ViewModel.Tabs];

		Point from = sut.CenterOf(sut.Tabs.GetHeaderText(tabs[0].Name));

		Point to = sut.CenterOf(sut.Tabs.GetHeaderText(tabs[1].Name));

		// Act
		sut.Drag(from, to);

		// Assert
		sut.ViewModel.Tabs
			.Should()
			.Equal(tabs[1], tabs[0]);

		((IViewCache)template)
			.DidNotReceiveWithAnyArgs()
			.Remove(tabs[0]);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: an encoding chosen in the status bar reads the text of the tab again
	/// from the same bytes.
	/// </summary>
	[AvaloniaTest]
	public void EncodingBlock_Reads_The_Text_Again_In_The_Chosen_Encoding()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			viewFactory
				.CreateUserControl<NotepadTabView>(Arg.Any<object[]>())
				.Returns(x => new NotepadTabView((NotepadTabViewModel)x.Arg<object[]>()[0]));

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			// The choice of an encoding is posted to the UI thread.
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			// The text read again waits for a pause in typing to be written, which does not come here.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel viewModel = mock.Create<NotepadViewModel>();

		// The tabs open before the window, as when the notepad opens.
		viewModel.LoadTabs();

		NotepadWindow sut = new(viewModel);

		// The application adds the template once its services are built, which the tests do without.
		sut
			.DataTemplates
			.Add(mock.Create<DocumentTabTemplate>());

		NotepadTabViewModel tab = sut
			.ViewModel
			.Tabs[0];

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		ChoiceSelector encodings = GetEncodingBlock(sut);

		// Act
		encodings.SetCurrentValue(ChoiceSelector.SelectedChoiceProperty, Encoding.Unicode.WebName);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		tab.Editor.Document.Text
			.Should()
			.Be(Encoding.Unicode.GetString(Encoding.UTF8.GetBytes("Text")));
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: an encoding that cannot read the text gives way in the status bar to
	/// the one the text is in.
	/// </summary>
	[AvaloniaTest]
	public void EncodingBlock_Takes_Back_A_Choice_That_Cannot_Read_The_Text()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			viewFactory
				.CreateUserControl<NotepadTabView>(Arg.Any<object[]>())
				.Returns(x => new NotepadTabView((NotepadTabViewModel)x.Arg<object[]>()[0]));

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			// Three bytes, which UTF-16 cannot read.
			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Tex"));

			builder.RegisterInstance(viewFactory);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			// The choice of an encoding is posted to the UI thread.
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel viewModel = mock.Create<NotepadViewModel>();

		// The tabs open before the window, as when the notepad opens.
		viewModel.LoadTabs();

		NotepadWindow sut = new(viewModel);

		// The application adds the template once its services are built, which the tests do without.
		sut
			.DataTemplates
			.Add(mock.Create<DocumentTabTemplate>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		ChoiceSelector encodings = GetEncodingBlock(sut);

		// Act
		encodings.SetCurrentValue(ChoiceSelector.SelectedChoiceProperty, Encoding.Unicode.WebName);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		encodings.SelectedChoice
			.Should()
			.Be(Encoding.UTF8.WebName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.PreviousTab" />: a selected tab leaves the tab selected before it as the previous one.
	/// </summary>
	[AvaloniaTest]
	public void PreviousTab_Follows_The_Selected_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.ViewModel.SelectedTab = sut
			.ViewModel
			.Tabs[0];

		// Assert
		sut.ViewModel.PreviousTab
			.Should()
			.BeSameAs(sut.ViewModel.Tabs[1]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: a window that opens chooses its first tab for a moment, which reads
	/// the file of that tab that could not be opened no second time.
	/// </summary>
	[AvaloniaTest]
	public void SelectedTab_Reads_No_File_Again_As_The_Window_Opens()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			NotepadViewSettings settings = new()
			{
				SelectedTabFileName = "b.txt",
				Tabs = []
			};

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			// The file of the first tab cannot be opened.
			textFiles
				.Read("a.txt")
				.Returns((byte[]?)null);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			// The tries and the messages are posted to the UI thread.
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel viewModel = mock.Create<NotepadViewModel>();

		// The tabs open before the window, as when the notepad opens.
		viewModel.LoadTabs();

		// Act
		NotepadWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		textFiles
			.Received(1)
			.Read("a.txt");
	}

	/// <summary>
	/// <see cref="NotepadWindow" />: the notepad shows its messages over the tabs in a snackbar host of its own, apart from
	/// the one of the main window.
	/// </summary>
	[AvaloniaTest]
	public void SnackbarHost_Is_The_One_Of_The_Notepad()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		// Act
		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// Assert
		sut.SnackbarHost.HostName
			.Should()
			.Be(SnackbarHostIdentifiers.Notepad);

		sut.Tabs.GetLogicalAncestors()
			.Should()
			.Contain(sut.SnackbarHost);
	}

	/// <summary>
	/// <see cref="NotepadTabViewModel.Name" />: a name given to an open tab shows in its header at once.
	/// </summary>
	[AvaloniaTest]
	public void Tabs_Show_A_New_Name_Of_Their_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.ViewModel.Tabs[0].Name = "Notes";

		// Assert
		IEnumerable<string?> texts = sut
			.Tabs
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Select(x => x.Text);

		texts
			.Should()
			.Contain("Notes");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: the window shows the editor of the selected tab, which the template of
	/// the document tabs builds.
	/// </summary>
	[AvaloniaTest]
	public void Tabs_Show_The_Editor_Of_The_Selected_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateUserControl<NotepadTabView>(Arg.Any<object[]>())
				.Returns(x => new NotepadTabView((NotepadTabViewModel)x.Arg<object[]>()[0]));

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// The application adds the template once its services are built, which the tests do without.
		sut
			.DataTemplates
			.Add(mock.Create<DocumentTabTemplate>());

		sut
			.ViewModel
			.AddTabCommand
			.Execute(null);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.ViewModel.SelectedTab = sut
			.ViewModel
			.Tabs[0];

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.Tabs.GetVisualDescendants().OfType<NotepadTabView>().Single().DataContext
			.Should()
			.BeSameAs(sut.ViewModel.Tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadTabViewModel.Name" />: a tab of the window shows the name of its tab.
	/// </summary>
	[AvaloniaTest]
	public void Tabs_Show_Their_Names()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		// Act
		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		IEnumerable<string?> texts = sut
			.Tabs
			.ContainerFromIndex(0)!
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Select(x => x.Text);

		texts
			.Should()
			.Contain(sut.ViewModel.Tabs[0].Name);
	}

	/// <summary>
	/// <see cref="NotepadTabViewModel.Name" />: a long name is cut at the width of a tab header and shown whole in a tip.
	/// </summary>
	[AvaloniaTest]
	public void Tabs_Trim_A_Long_Name_With_A_Tip()
	{
		// Arrange
		string name = RandomString.Create(200);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadWindow sut = new(mock.Create<NotepadViewModel>());

		sut.ViewModel.Tabs[0].Name = name;

		// Act
		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		ToolTip.GetTip(sut.Tabs.GetHeaderText(name))
			.Should()
			.Be(name);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the encoding block of the status bar of the editor the tabs of the window show.
	/// </summary>
	private static ChoiceSelector GetEncodingBlock(NotepadWindow window)
	{
		return window
			.Tabs
			.GetVisualDescendants()
			.OfType<ChoiceSelector>()
			.Single(static x => x.Name == "EncodingBlock");
	}

	/// <summary>
	/// Returns the text area of the upper half of the editor the tabs of the window show.
	/// </summary>
	private static TextArea GetShownTextArea(NotepadWindow window)
	{
		return window
			.Tabs
			.GetVisualDescendants()
			.OfType<NotepadTabView>()
			.Single()
			.Editor
			.Editor
			.PrimaryEditor
			.TextArea;
	}
	#endregion
}
