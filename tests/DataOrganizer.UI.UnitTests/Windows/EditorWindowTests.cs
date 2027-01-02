using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Services;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Hierarchy.Storage.Services;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Messages;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Attributes;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.ContentSearch;
using DataOrganizer.UI.ViewModels.Hierarchy;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Views;
using DataOrganizer.UI.Windows;
using DataOrganizer.Workflows.AppLifecycle.Services;
using DataOrganizer.Workflows.HierarchyScenarios.Interfaces;
using MapsterMapper;
using Material.Icons;
using Material.Icons.Avalonia;
using Material.Styles.Controls;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Windows;

/// <summary>
/// Tests of <see cref="EditorWindow" /> type.
/// </summary>
[TestFixture]
internal sealed class EditorWindowTests
{
	#region Data
	/// <summary>
	/// Time longer than the pause between the selection of a shown object and its highlight.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="EditorViewModel.AddCoreAsync" />: an object added to a checked folder by an editor that answers on another
	/// thread shows the folder checked in part.
	/// </summary>
	[AvaloniaTest]
	public async Task AddAsync_Answered_On_Another_Thread_Shows_The_Checked_Folder_Partly_Checked()
	{
		// Arrange
		FileDto checkedFile = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [checkedFile]);

		FileDto added = ItemDtoFactory.CreateFileDto();

		TaskCompletionSource<ExplorerItemDtoBase?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(folder);

			session.SetExpanded(folder.Id, true);

			session.SetChecked(folder.Id, true);

			session.SetChecked(checkedFile.Id, true);

			// The editor puts the object into the tree before its answer comes.
			hierarchyEditor
				.AddAsync(
					Arg.Any<string>(),
					EntityKind.File,
					folder,
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(_ =>
				{
					added.Parent = folder;

					folder
						.Children
						.Add(added);

					return answer.Task;
				});

			// The editor and the check marks share one messenger.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder.RegisterInstance(hierarchyEditor);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task<ExplorerItemDtoBase?> adding = viewModel.AddCoreAsync(
			RandomString.Create(10),
			EntityKind.File,
			folder);

		await Task.Run(() => answer.SetResult(added));

		Dispatcher
			.UIThread
			.RunJobs();

		await adding;

		bool? folderShown = sut
			.FindRowCheckBox(folder)!
			.IsChecked;

		// Assert
		folderShown
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.AddCoreAsync" />: the folder an object is added to is shown expanded and saved so.
	/// </summary>
	[AvaloniaTest]
	public async Task AddAsync_Expands_The_Folder_Of_The_Object_Added()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IMapper mapper = Substitute.For<IMapper>();

			dbAccess
				.AddEntityAsync(Arg.Any<AddEntityParameters>())
				.Returns(Substitute.For<ExplorerItemBase>());

			mapper
				.Map<ExplorerItemBase, ExplorerItemDtoBase>(Arg.Any<ExplorerItemBase>())
				.Returns(ItemDtoFactory.CreateFileDto());

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(mapper);

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<HierarchyEditor>()
				.As<IHierarchyEditor>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(folder);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		await viewModel.AddCoreAsync(
			RandomString.Create(10),
			EntityKind.File,
			folder);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isExpanded = sut.FindTreeItem(folder) is { IsExpanded: true };

		// Assert
		isExpanded
			.Should()
			.BeTrue();

		await propertyWriter
			.Received(1)
			.UpdateIsExpandedAsync(folder.Id, true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.AddCommand" />: an object added to a checked folder after the dialog answers shows the
	/// folder checked in part.
	/// </summary>
	[AvaloniaTest]
	public async Task AddCommand_Answered_By_The_Dialog_Later_Shows_The_Checked_Folder_Partly_Checked()
	{
		// Arrange
		FileDto checkedFile = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [checkedFile]);

		TaskCompletionSource<EntityCreationResult?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IDialogService dialogService = Substitute.For<IDialogService>();

			IMapper mapper = Substitute.For<IMapper>();

			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(folder);

			session.SetExpanded(folder.Id, true);

			session.SetChecked(folder.Id, true);

			session.SetChecked(checkedFile.Id, true);

			dbAccess
				.AddEntityAsync(Arg.Any<AddEntityParameters>())
				.Returns(Substitute.For<ExplorerItemBase>());

			dialogService
				.ShowEntityCreationAsync(Arg.Any<string?>())
				.Returns(answer.Task);

			mapper
				.Map<ExplorerItemBase, ExplorerItemDtoBase>(Arg.Any<ExplorerItemBase>())
				.Returns(ItemDtoFactory.CreateFileDto());

			// The editor and the check marks share one messenger.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(dialogService);

			builder.RegisterInstance(mapper);

			builder
				.RegisterType<HierarchyEditor>()
				.As<IHierarchyEditor>();

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task adding = viewModel
			.AddCommand
			.ExecuteAsync(folder);

		answer.SetResult(new EntityCreationResult(RandomString.Create(10), EntityKind.File));

		await adding;

		Dispatcher
			.UIThread
			.RunJobs();

		bool? folderShown = sut
			.FindRowCheckBox(folder)!
			.IsChecked;

		// Assert
		folderShown
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetCheckAllCommand" />: a click on the check all switch shows every row of the tree
	/// checked.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Check_All_Switch_Checks_Every_Row()
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.AddRange([first, second]);

			// The editor and the check marks share one messenger.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Click(sut.CheckAllSwitch);

		Dispatcher
			.UIThread
			.RunJobs();

		bool?[] shown =
		[
			sut.FindRowCheckBox(first)!.IsChecked,
			sut.FindRowCheckBox(second)!.IsChecked
		];

		// Assert
		shown
			.Should()
			.OnlyContain(static x => x == true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ToggleCheckCommand" />: a click on the check box of a row checks the object, and its
	/// folder with an unchecked object shows itself checked in part.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Check_Box_Of_A_Row_Shows_Its_Folder_Partly_Checked()
	{
		// Arrange
		FileDto checkedFile = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [checkedFile, ItemDtoFactory.CreateFileDto()]);

		WorkSession session = new()
		{
			IsMultipleSelection = true
		};

		session
			.Hierarchy
			.Add(folder);

		session.SetExpanded(folder.Id, true);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The editor and the check marks share one messenger.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Click(sut.FindRowCheckBox(checkedFile)!);

		Dispatcher
			.UIThread
			.RunJobs();

		bool? folderShown = sut
			.FindRowCheckBox(folder)!
			.IsChecked;

		// Assert
		bool?[] states = [session.IsChecked(checkedFile.Id), folderShown];

		states
			.Should()
			.Equal(true, null);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.HideCommand" />: a click on the close button of the content search hides it and gives
	/// the focus back to where it was before.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Close_Button_Of_The_Content_Search_Returns_The_Focus()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.ObjectSearchInput
			.Focus();

		sut.Click(sut.ContentSearchSwitch);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Click(FindContentSearchView(sut).ContentSearchClose);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isReturned = sut
			.ObjectSearchInput
			.IsFocused;

		// Assert
		viewModel.ContentSearch.IsOpen
			.Should()
			.BeFalse();

		isReturned
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ToggleCommand" />: a second click on the switch of the toolbar hides the content
	/// search and gives the focus back to where it was before the first one.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Content_Search_Switch_Again_Returns_The_Focus()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.ObjectSearchInput
			.Focus();

		sut.Click(sut.ContentSearchSwitch);

		Dispatcher
			.UIThread
			.RunJobs();

		bool wasInPanel = FindContentSearchBox(sut).IsFocused;

		// Act
		sut.Click(sut.ContentSearchSwitch);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isReturned = sut
			.ObjectSearchInput
			.IsFocused;

		// Assert
		wasInPanel
			.Should()
			.BeTrue();

		isReturned
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ToggleCommand" />: a click on the switch of the toolbar shows the content search
	/// with the focus in its search box.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Content_Search_Switch_Shows_The_Panel_And_Focuses_Its_Box()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Click(sut.ContentSearchSwitch);

		Dispatcher
			.UIThread
			.RunJobs();

		TextBox searchBox = FindContentSearchBox(sut);

		bool isShown = searchBox.IsEffectivelyVisible;

		bool isFocused = searchBox.IsFocused;

		bool? isSwitchChecked = sut
			.ContentSearchSwitch
			.IsChecked;

		// Assert
		isShown
			.Should()
			.BeTrue();

		isFocused
			.Should()
			.BeTrue();

		isSwitchChecked
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: a click on the copy history button opens the side sheet with the focus inside it, so that
	/// Escape reaches the sheet at once.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Copy_History_Button_Moves_The_Focus_Into_The_Side_Sheet()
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(x => ReferenceEquals(x.Command, viewModel.ShowCopyHistoryCommand));

		// Act
		sut.Click(sut.CenterOf(button));

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpened = viewModel.IsRightSideSheetOpened;

		bool isFocusInside = sut
			.GetVisualDescendants()
			.OfType<SideSheet>()
			.Single()
			.IsKeyboardFocusWithin;

		// Assert
		isOpened
			.Should()
			.BeTrue();

		isFocusInside
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: a click on the executing files button while the side sheet shows the copy history moves
	/// the focus into the sheet again, so that Escape reaches it at once.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Executing_Files_Button_Moves_The_Focus_Into_The_Open_Side_Sheet()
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(x => ReferenceEquals(x.Command, viewModel.ShowExecutingFilesCommand));

		// Act
		sut.Click(sut.CenterOf(button));

		Dispatcher
			.UIThread
			.RunJobs();

		RightSideSheetContentKind content = viewModel.RightSideSheetContent;

		bool isFocusInside = sut
			.GetVisualDescendants()
			.OfType<SideSheet>()
			.Single()
			.IsKeyboardFocusWithin;

		// Assert
		content
			.Should()
			.Be(RightSideSheetContentKind.ExecutingFiles);

		isFocusInside
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFavoritesCommand" />: the item of the side menu switches to the favorites.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Favorites_Menu_Item_Switches_To_The_Favorites()
	{
		// Arrange
		FileDto favorite = ItemDtoFactory.CreateFileDto();

		favorite.IsFavorite = true;

		IMainWindowLauncher mainWindowLauncher = Substitute.For<IMainWindowLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(mainWindowLauncher);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(favorite);

		EditorWindow sut = new(viewModel);

		sut.Show();

		// The menu is in the side drawer, which the user opens first.
		viewModel.IsLeftDrawerOpened = true;

		Dispatcher
			.UIThread
			.RunJobs();

		NavigationDrawer drawer = sut
			.GetLogicalDescendants()
			.OfType<NavigationDrawer>()
			.Single();

		FlyoutButton item = ((Panel)drawer.LeftDrawerContent!).Children
			.OfType<FlyoutButton>()
			.Single(x => x.Command == viewModel.ShowFavoritesCommand);

		// The drawer slides in on the render clock, which a headless test never advances, so a click would miss the item.
		IInvokeProvider invoker = (IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(item);

		// Act
		invoker.Invoke();

		// Assert
		mainWindowLauncher
			.Received(1)
			.SwitchToFavorites();
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetMultipleSelectionCommand" />: a click on the multiple selection switch shows the check
	/// boxes of the rows.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Multiple_Selection_Switch_Shows_The_Check_Boxes()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The delete button reads the checks once the mode is on.
			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Click(sut.MultipleSelectionSwitch);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isVisible = sut
			.FindRowCheckBox(file)!
			.IsVisible;

		// Assert
		isVisible
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewModelBase.ShowNotepadCommand" />: a click on the notepad button of the title bar opens the notepad
	/// for the window.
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

		EditorWindow sut = new(mock.Create<EditorViewModel>());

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
	/// <see cref="EditorViewModel.CollapseAllFoldersCommand" />: every folder of the tree is shown collapsed, nested ones too,
	/// and nothing stays selected.
	/// </summary>
	[AvaloniaTest]
	public async Task CollapseAllFoldersCommand_Collapses_Every_Folder_And_Clears_The_Selection()
	{
		// Arrange
		FolderDto outer = ItemDtoFactory.CreateFolderDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		inner.Parent = outer;

		outer
			.Children
			.Add(inner);

		file.Parent = inner;

		inner
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem outerItem = sut.FindTreeItem(outer)!;

		outerItem.SetCurrentValue(TreeViewItem.IsExpandedProperty, true);

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem innerItem = sut.FindTreeItem(inner)!;

		innerItem.SetCurrentValue(TreeViewItem.IsExpandedProperty, true);

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.FindTreeItem(file)!
			.SetCurrentValue(TreeViewItem.IsSelectedProperty, true);

		Dispatcher
			.UIThread
			.RunJobs();

		TreeView tree = sut
			.GetVisualDescendants()
			.OfType<TreeView>()
			.Single();

		// The tree shows the folders expanded and the file selected first, so the collapse has something to undo.
		bool wasShown = outerItem.IsExpanded && innerItem.IsExpanded && tree.SelectedItem is not null;

		// Act
		await viewModel
			.CollapseAllFoldersCommand
			.ExecuteAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		bool[] states = [outerItem.IsExpanded, innerItem.IsExpanded];

		object? selected = tree.SelectedItem;

		// Assert
		wasShown
			.Should()
			.BeTrue();

		states
			.Should()
			.OnlyContain(static x => !x);

		selected
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorWindow()" />: the separator and the seeding items at the end of the menu are shown only in a debug
	/// build.
	/// </summary>
	[AvaloniaTest]
	public void Constructor_Shows_The_Seeding_Items_Only_In_A_Debug_Build()
	{
		// Act
		EditorWindow sut = new();

		// Assert
		Control[] items =
		[
			sut.SeedingSeparator,
			sut.SampleSeeding,
			sut.LargeSampleSeeding,
			sut.BrokenSampleSeeding,
			sut.ClipboardHistorySeeding
		];

		// The failure names the elements: in an optimized build the message can quote another assertion.
		items.Where(x => x.IsVisible != AppInfo.IsDebug).Select(x => x.Name)
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Height" />: a drag of the splitter over the content search changes its height.
	/// </summary>
	[AvaloniaTest]
	public void ContentSearch_Height_Follows_The_Splitter()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ContentSearch
			.ShowCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		double height = viewModel
			.ContentSearch
			.Height;

		Point start = sut.CenterOf(sut.ContentSearchSplitter);

		// Act
		sut.Drag(start, start + new Vector(0.0, 30.0));

		// Assert
		viewModel.ContentSearch.Height
			.Should()
			.BeApproximately(height - 30.0, 0.01);
	}

	/// <summary>
	/// <see cref="EditorWindow" />: the context menu of an object in the tree hands the object to its commands.
	/// </summary>
	[AvaloniaTest]
	public void ContextMenu_Of_An_Object_In_The_Tree_Passes_The_Object_To_Its_Commands([Values] bool isFolder)
	{
		// Arrange
		ExplorerItemDtoBase dto = isFolder ? ItemDtoFactory.CreateFolderDto() : ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.Add(dto);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = sut.FindTreeRow(dto)!;

		// Act
		row
			.ContextFlyout!
			.ShowAt(row);

		Dispatcher
			.UIThread
			.RunJobs();

		object?[] parameters =
		[
			.. ((Control)((Flyout)row.ContextFlyout!).Content!)
				.GetLogicalDescendants()
				.OfType<Button>()
				.Where(static x => x.Command is not null)
				.Select(static x => x.CommandParameter)
		];

		row
			.ContextFlyout
			.Hide();

		// Assert
		parameters
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(x => ReferenceEquals(x, dto));
	}

	/// <summary>
	/// <see cref="EditorViewModel.CopyContentByContextMenuCommand" />: the copy from the menu of a file in the tree
	/// highlights the file there.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyContentByContextMenuCommand_Highlights_The_File_In_The_Tree()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileTextCopier fileTextCopier = Substitute.For<IFileTextCopier>();

			dbAccess
				.ExistsAsync(file.Id)
				.Returns(true);

			fileTextCopier
				.CopyAsync(file, Arg.Any<string>())
				.Returns(FileTextStatus.Text);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileTextCopier);

			builder
				.RegisterType<ContentCopier>()
				.As<IContentCopier>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem item = sut.FindTreeItem(file)!;

		IBrush? background = item.Background;

		// Act
		await viewModel
			.CopyContentByContextMenuCommand
			.ExecuteAsync(file);

		IBrush? highlight = item.Background;

		// Assert
		highlight
			.Should()
			.NotBeSameAs(background);
	}

	/// <summary>
	/// <see cref="EditorViewModel.CopyNameCommand" />: the copied name of an object highlights the object in the tree.
	/// </summary>
	[AvaloniaTest]
	public void CopyNameCommand_Highlights_The_Object_In_The_Tree()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem item = sut.FindTreeItem(file)!;

		IBrush? background = item.Background;

		// Act
		viewModel
			.CopyNameCommand
			.Execute(file);

		IBrush? highlight = item.Background;

		// Assert
		highlight
			.Should()
			.NotBeSameAs(background);
	}

	/// <summary>
	/// <see cref="EditorViewModel.CopyNameCommand" />: the name of an object goes to the clipboard as an ordinary text.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyNameCommand_Writes_The_Name_To_The_Clipboard()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(clipboardWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel
			.CopyNameCommand
			.Execute(file);

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync(file.Name, false);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ShowCommand" />: the keys leave the content search alone under an open dialog.
	/// </summary>
	[AvaloniaTest]
	public void Ctrl_Shift_F_Does_Nothing_Under_A_Dialog()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.MainDialogHost
			.DialogContent = new TextBox();

		sut
			.MainDialogHost
			.IsOpen = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.PressContentSearchKeys();

		// Assert
		viewModel.ContentSearch.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ShowContentSearchMessage)" />: the keys pressed in the note of an object show the
	/// content search with the text selected there and not the one selected in the editor; the note closes, and Escape gives
	/// the focus back to where it was before the note.
	/// </summary>
	[AvaloniaTest]
	public void Ctrl_Shift_F_In_A_Note_Searches_For_Its_Selection()
	{
		// Arrange
		// The messenger of the application, through which the note asks for the search.
		WeakReferenceMessenger
			.Default
			.Register<SelectedTextMessage>(this, static (_, message) => message.Reply(new SelectedText("other", ObjectId: null)));

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder.RegisterInstance<IMessenger>(WeakReferenceMessenger.Default);

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(ItemDtoFactory.CreateFileDto(note: [1]));

		EditorWindow sut = new(viewModel);

		// The markup resolves the reader of notes from the services of the running application, which a test has not.
		sut.Styles.Add(new Style(static x => x.OfType<NoteView>())
		{
			Setters =
			{
				new Setter(NoteView.NoteProperty, "needle")
			}
		});

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.ObjectSearchInput
			.Focus();

		NoteView note = sut
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		note.OpenNote();

		SelectableTextBlock text = note.GetNoteText();

		text.Focus();

		text.SelectAll();

		// Act
		sut.PressContentSearchKeys();

		Dispatcher
			.UIThread
			.RunJobs();

		bool isBoxFocused = FindContentSearchBox(sut).IsFocused;

		sut.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Assert
		viewModel.ContentSearch.Text
			.Should()
			.Be("needle");

		isBoxFocused
			.Should()
			.BeTrue();

		note.IsNoteOpen
			.Should()
			.BeFalse();

		viewModel.ContentSearch.IsOpen
			.Should()
			.BeFalse();

		sut.ObjectSearchInput.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ShowCommand" />: the keys show the content search while nothing in the window has
	/// the focus, as after its start, and from inside it.
	/// </summary>
	[AvaloniaTest]
	public void Ctrl_Shift_F_Shows_The_Content_Search([Values] bool isFocusInside)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		if (isFocusInside)
		{
			sut
				.ObjectSearchInput
				.Focus();
		}

		// Act
		sut.PressContentSearchKeys();

		Dispatcher
			.UIThread
			.RunJobs();

		bool isFocused = FindContentSearchBox(sut).IsFocused;

		// Assert
		isFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: a checked object deleted by a scenario that answers on another thread
	/// shows its folder with the unchecked rest unchecked.
	/// </summary>
	[AvaloniaTest]
	public async Task DeleteAsync_Answered_On_Another_Thread_Shows_The_Folder_Of_The_Deleted_Unchecked()
	{
		// Arrange
		FileDto checkedFile = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [checkedFile, ItemDtoFactory.CreateFileDto()]);

		TaskCompletionSource<bool> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(folder);

			session.SetExpanded(folder.Id, true);

			session.SetChecked(folder.Id, null);

			session.SetChecked(checkedFile.Id, true);

			// The scenario takes the object out of the tree before its answer comes.
			deletion
				.DeleteAsync(checkedFile, Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(_ =>
				{
					folder
						.Children
						.Remove(checkedFile);

					return answer.Task;
				});

			// The editor and the check marks share one messenger.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder.RegisterInstance(deletion);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task<bool> deleting = viewModel.DeleteCoreAsync(checkedFile);

		await Task.Run(() => answer.SetResult(true));

		Dispatcher
			.UIThread
			.RunJobs();

		await deleting;

		bool? folderShown = sut
			.FindRowCheckBox(folder)!
			.IsChecked;

		// Assert
		folderShown
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: in the multiple selection mode a checked object deleted by a scenario
	/// that answers on another thread shows its folder with the unchecked rest unchecked.
	/// </summary>
	[AvaloniaTest]
	public async Task DeleteCommand_Answered_On_Another_Thread_Shows_The_Folder_Of_The_Deleted_Unchecked()
	{
		// Arrange
		FileDto checkedFile = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [checkedFile, ItemDtoFactory.CreateFileDto()]);

		TaskCompletionSource<IReadOnlyList<ExplorerItemDtoBase>> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(folder);

			session.SetExpanded(folder.Id, true);

			session.SetChecked(folder.Id, null);

			session.SetChecked(checkedFile.Id, true);

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			// The scenario takes the object out of the tree before its answer comes.
			deletion
				.DeleteManyAsync(
					Arg.Is<IReadOnlyList<ExplorerItemDtoBase>>(x => x.Count == 1 && x[0] == checkedFile),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(_ =>
				{
					folder
						.Children
						.Remove(checkedFile);

					return answer.Task;
				});

			// The editor and the check marks share one messenger.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(deletion);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task deleting = viewModel
			.DeleteCommand
			.ExecuteAsync(null);

		await Task.Run(() => answer.SetResult([checkedFile]));

		Dispatcher
			.UIThread
			.RunJobs();

		await deleting;

		bool? folderShown = sut
			.FindRowCheckBox(folder)!
			.IsChecked;

		// Assert
		folderShown
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: the command of the toolbar deletes the object the user selects in the
	/// tree.
	/// </summary>
	[AvaloniaTest]
	public async Task DeleteCommand_Deletes_The_Object_Selected_In_The_Tree()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(deletion);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut.Click(sut.CenterOf(sut.FindTreeRow(file)!));

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		await viewModel
			.DeleteCommand
			.ExecuteAsync(null);

		// Assert
		await deletion.Received(1).DeleteAsync(
			file,
			Arg.Any<Collection<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the rows of the copy history that the side sheet shows bind without
	/// an error while the editor closes.
	/// </summary>
	[AvaloniaTest]
	public void Dispose_Binds_The_Shown_Copy_History_Without_An_Error()
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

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
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		int shownFiles = sut
			.GetVisualDescendants()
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
	/// <see cref="EditorWindow" />: a double click on a file in the tree opens the context menu of the file.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_A_File_In_The_Tree_Opens_Its_Context_Menu()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Grid item = sut.FindTreeRow(file)!;

		Point point = sut.CenterOf(item);

		// Act
		sut.Click(point);

		sut.Click(point);

		bool isOpen = item.ContextFlyout is { IsOpen: true };

		item
			.ContextFlyout?
			.Hide();

		// Assert
		isOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewModelBase.CenterNotepadCommand" />: a double click on the notepad button of the title bar brings the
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

		EditorWindow sut = new(mock.Create<EditorViewModel>());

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
	/// <see cref="EditorViewModel.EditingFiles" />: the tabs view of a loaded window opens the tabs the work session keeps.
	/// </summary>
	[AvaloniaTest]
	public void EditingFiles_Restores_The_Tabs_Of_The_Session_When_The_Window_Loads()
	{
		// Arrange
		// A kind with no editor keeps the content of the tab light.
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 2, kind: EntityKind.Folder)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				EditorTabs = new()
				{
					Files = files,
					PreviousFile = files[0],
					SelectedFile = files[1]
				}
			};

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		// Act
		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.EditingFiles.Items
			.Should()
			.Equal(files);
	}

	/// <summary>
	/// <see cref="EditorWindow" />: Escape right after a click on the copy history button closes the side sheet the click
	/// opened.
	/// </summary>
	[AvaloniaTest]
	public void Escape_After_A_Click_On_The_Copy_History_Button_Closes_The_Side_Sheet()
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(x => ReferenceEquals(x.Command, viewModel.ShowCopyHistoryCommand));

		sut.Click(sut.CenterOf(button));

		Dispatcher
			.UIThread
			.RunJobs();

		bool wasOpened = viewModel.IsRightSideSheetOpened;

		// Act
		sut.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		sut.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpened = viewModel.IsRightSideSheetOpened;

		// Assert
		wasOpened
			.Should()
			.BeTrue();

		isOpened
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.HideCommand" />: Escape in the search box hides the content search and keeps the text.
	/// </summary>
	[AvaloniaTest]
	public void Escape_In_The_Content_Search_Box_Hides_The_Panel_And_Keeps_The_Text()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ContentSearch
			.Text = "query";

		viewModel
			.ContentSearch
			.ShowCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		// Assert
		viewModel.ContentSearch.IsOpen
			.Should()
			.BeFalse();

		viewModel.ContentSearch.Text
			.Should()
			.Be("query");
	}

	/// <summary>
	/// <see cref="EditorWindow" />: Escape with the focus inside the side sheet closes the sheet.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Inside_The_Side_Sheet_Closes_It([Values] bool isSearchBoxFocused)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Visual[] list =
		[
			.. sut
				.GetVisualDescendants()
				.OfType<CopyHistoryView>()
				.Single()
				.GetVisualDescendants()
		];

		InputElement target = isSearchBoxFocused
			? list.OfType<TextBox>().First()
			: list.OfType<Button>().First(static x => x.DataContext is FileDto);

		target.Focus();

		Dispatcher
			.UIThread
			.RunJobs();

		bool wasFocusInside = sut
			.GetVisualDescendants()
			.OfType<SideSheet>()
			.Single()
			.IsKeyboardFocusWithin;

		// Act
		sut.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		sut.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpened = viewModel.IsRightSideSheetOpened;

		// Assert
		wasFocusInside
			.Should()
			.BeTrue();

		isOpened
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: Escape with the focus outside the side sheet leaves the sheet open.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Outside_The_Side_Sheet_Leaves_It_Open()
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.NotepadButton
			.Focus();

		Dispatcher
			.UIThread
			.RunJobs();

		bool wasButtonFocused = sut
			.NotepadButton
			.IsKeyboardFocusWithin;

		// Act
		sut.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		sut.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpened = viewModel.IsRightSideSheetOpened;

		// Assert
		wasButtonFocused
			.Should()
			.BeTrue();

		isOpened
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: Escape that a part of the side sheet takes for itself, as the open menu of a row does,
	/// leaves the sheet open.
	/// </summary>
	[AvaloniaTest]
	public void Escape_Taken_Inside_The_Side_Sheet_Leaves_It_Open()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = sut
			.GetVisualDescendants()
			.OfType<CopyHistoryView>()
			.Single()
			.GetVisualDescendants()
			.OfType<Button>()
			.First(static x => x.DataContext is FileDto);

		// The row takes the key, as the presenter of its open menu does.
		button.KeyDown += static (_, e) => e.Handled |= e.Key == Key.Escape;

		button.Focus();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		sut.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpened = viewModel.IsRightSideSheetOpened;

		// Assert
		isOpened
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: a folder the user expands in the tree is shown expanded again when the editor opens the
	/// next time, also in the read-only mode that does not save it.
	/// </summary>
	[AvaloniaTest]
	public void Expand_Of_A_Folder_In_The_Tree_Lasts_Until_The_Editor_Opens_Again([Values] bool isReadOnly)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		file.Parent = folder;

		folder
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel first = mock.Create<EditorViewModel>();

		first.IsReadOnly = isReadOnly;

		first
			.Hierarchy
			.Add(folder);

		EditorWindow firstWindow = new(first);

		firstWindow.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		firstWindow
			.FindTreeItem(folder)!
			.SetCurrentValue(TreeViewItem.IsExpandedProperty, true);

		Dispatcher
			.UIThread
			.RunJobs();

		// The switch to the favorites closes the window and drops its view model.
		firstWindow.Close();

		first.Dispose();

		using ILifetimeScope scope = mock
			.Container
			.BeginLifetimeScope();

		EditorWindow sut = new(scope.Resolve<EditorViewModel>());

		// Act
		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		bool isExpanded = sut.FindTreeItem(folder) is { IsExpanded: true };

		// Assert
		isExpanded
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: a folder the user expands in the tree is saved expanded.
	/// </summary>
	[AvaloniaTest]
	public async Task Expand_Of_A_Folder_In_The_Tree_Saves_It_Expanded()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		file.Parent = folder;

		folder
			.Children
			.Add(file);

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(folder);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem item = sut.FindTreeItem(folder)!;

		// Act
		item.SetCurrentValue(TreeViewItem.IsExpandedProperty, true);

		// Assert
		await propertyWriter
			.Received(1)
			.UpdateIsExpandedAsync(folder.Id, true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExpandAllFoldersCommand" />: every folder of the tree is shown expanded, nested ones too.
	/// </summary>
	[AvaloniaTest]
	public async Task ExpandAllFoldersCommand_Expands_Every_Folder_Of_The_Tree()
	{
		// Arrange
		FolderDto outer = ItemDtoFactory.CreateFolderDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		inner.Parent = outer;

		outer
			.Children
			.Add(inner);

		file.Parent = inner;

		inner
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		await viewModel
			.ExpandAllFoldersCommand
			.ExecuteAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		bool[] states =
		[
			sut.FindTreeItem(outer) is { IsExpanded: true },
			sut.FindTreeItem(inner) is { IsExpanded: true }
		];

		bool isFileShown = sut.FindTreeItem(file) is { IsEffectivelyVisible: true };

		// Assert
		states
			.Should()
			.OnlyContain(static x => x);

		isFileShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ViewModelBase.IsClipboardHistoryEnabled" />: the clipboard history seeding item of the open menu is
	/// unavailable while the history is off, and only then has a tip that tells why.
	/// </summary>
	[AvaloniaTest]
	public void IsClipboardHistoryEnabled_Gives_The_Seeding_Item_A_Tip_Only_While_Off([Values] bool isEnabled)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel.IsClipboardHistoryEnabled = isEnabled;

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.IsLeftDrawerOpened = true;

		Dispatcher
			.UIThread
			.RunJobs();

		bool isItemEnabled = sut
			.ClipboardHistorySeeding
			.IsEffectivelyEnabled;

		bool hasTip = ToolTip.GetTip(sut.ClipboardHistorySeeding) is not null;

		bool showsTipWhileDisabled = ToolTip.GetShowOnDisabled(sut.ClipboardHistorySeeding);

		// Assert
		isItemEnabled
			.Should()
			.Be(isEnabled);

		hasTip
			.Should()
			.Be(!isEnabled);

		showsTipWhileDisabled
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.IsMultipleSelection" />: outside the multiple selection mode the rows of the tree hide
	/// their check boxes.
	/// </summary>
	[AvaloniaTest]
	public void IsMultipleSelection_Off_Hides_The_Check_Boxes_Of_The_Rows()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		// Act
		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		bool isVisible = sut
			.FindRowCheckBox(file)!
			.IsVisible;

		// Assert
		isVisible
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ExplorerNodeViewModelBase.IsSelected" />: a choice in the tree made in a shown window that has not loaded
	/// yet is not saved.
	/// </summary>
	[AvaloniaTest]
	public async Task IsSelected_Is_Not_Saved_Before_The_Window_Loads()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow window = new(viewModel);

		// Shown, but not loaded until the dispatcher runs.
		window.Show();

		// Act
		viewModel.ShownNodes.Single().IsSelected = true;

		// Assert
		await propertyWriter
			.DidNotReceive()
			.UpdateIsSelectedAsync(Arg.Any<ExplorerItemDtoBase>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="ExplorerNodeViewModelBase.IsSelected" />: a choice in the tree made while the window is hidden is not
	/// saved.
	/// </summary>
	[AvaloniaTest]
	public async Task IsSelected_Is_Not_Saved_While_The_Window_Is_Hidden()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow window = new(viewModel);

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		window.Hide();

		// Act
		viewModel.ShownNodes.Single().IsSelected = true;

		// Assert
		await propertyWriter
			.DidNotReceive()
			.UpdateIsSelectedAsync(Arg.Any<ExplorerItemDtoBase>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="ExplorerNodeViewModelBase.IsSelected" />: a choice in the tree is saved once the window is loaded and
	/// visible.
	/// </summary>
	[AvaloniaTest]
	public async Task IsSelected_Is_Saved_Once_The_Window_Is_Shown()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow window = new(viewModel);

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.ShownNodes.Single().IsSelected = true;

		// Assert
		await propertyWriter
			.Received(1)
			.UpdateIsSelectedAsync(file, true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.NavigationColumnWidth" />: the width a dragged splitter gives the navigation column comes
	/// back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void NavigationColumnWidth_Follows_The_Navigation_Column()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel.Initialize(CreateWindowSettings(navigationColumnWidth: 150.0), windowWidth: 1000.0);

		EditorWindow sut = new(viewModel)
		{
			Width = 1000.0
		};

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		FindNavigationColumn(sut).Width = new GridLength(222.0);

		// Assert
		viewModel.NavigationColumnWidth
			.Should()
			.Be(222.0);
	}

	/// <summary>
	/// <see cref="EditorViewModel.NavigationColumnWidth" />: the width of the view model reaches the navigation column.
	/// </summary>
	[AvaloniaTest]
	public void NavigationColumnWidth_Reaches_The_Navigation_Column()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel.Initialize(CreateWindowSettings(navigationColumnWidth: 150.0), windowWidth: 1000.0);

		EditorWindow sut = new(viewModel)
		{
			Width = 1000.0
		};

		// Act
		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		GridLength width = FindNavigationColumn(sut).Width;

		// Assert
		width
			.Should()
			.Be(new GridLength(150.0));
	}

	/// <summary>
	/// <see cref="EditorWindow" />: an input inside the open note of a file in the tree opens no menu of the file and leaves
	/// its row unselected, while the menu of the note text opens where it belongs.
	/// </summary>
	[AvaloniaTest]
	[TestCaseSource(typeof(NoteInputCases), nameof(NoteInputCases.All))]
	[NoteHost(typeof(EditorWindow))]
	public void NoteInput_Leaves_A_File_Row_Alone(NoteInput input, int textMenuOpenings)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(note: [1]);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(600.0);

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel)
		{
			Height = 700.0,
			Width = 1000.0
		};

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = sut.FindTreeRow(file)!;

		NoteView note = row
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		// The markup resolves the reader of notes from the services of the running application, which a test has not.
		note.Note = "Note";

		note.OpenNote();

		// Act
		int openings = note.Give(input);

		bool isFileMenuOpen = row.ContextFlyout!.IsOpen;

		bool isTextMenuOpen = note.GetNoteText().ContextFlyout!.IsOpen;

		bool isSelected = sut.FindTreeItem(file)!.IsSelected;

		// Assert
		isFileMenuOpen
			.Should()
			.BeFalse();

		isTextMenuOpen
			.Should()
			.Be(textMenuOpenings > 0);

		openings
			.Should()
			.Be(textMenuOpenings);

		isSelected
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: an input inside the open note of a folder in the tree opens no menu of the folder and
	/// leaves its row collapsed and unselected, while the menu of the note text opens where it belongs.
	/// </summary>
	[AvaloniaTest]
	[TestCaseSource(typeof(NoteInputCases), nameof(NoteInputCases.All))]
	[NoteHost(typeof(EditorWindow))]
	public void NoteInput_Leaves_A_Folder_Row_Alone(NoteInput input, int textMenuOpenings)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [ItemDtoFactory.CreateFileDto()], note: [1]);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(600.0);

		viewModel
			.Hierarchy
			.Add(folder);

		EditorWindow sut = new(viewModel)
		{
			Height = 700.0,
			Width = 1000.0
		};

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = sut.FindTreeRow(folder)!;

		NoteView note = row
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		// The markup resolves the reader of notes from the services of the running application, which a test has not.
		note.Note = "Note";

		note.OpenNote();

		// Act
		int openings = note.Give(input);

		bool isFolderMenuOpen = row.ContextFlyout!.IsOpen;

		bool isTextMenuOpen = note.GetNoteText().ContextFlyout!.IsOpen;

		TreeViewItem item = sut.FindTreeItem(folder)!;

		bool isExpanded = item.IsExpanded;

		bool isSelected = item.IsSelected;

		// Assert
		isFolderMenuOpen
			.Should()
			.BeFalse();

		isTextMenuOpen
			.Should()
			.Be(textMenuOpenings > 0);

		openings
			.Should()
			.Be(textMenuOpenings);

		isExpanded
			.Should()
			.BeFalse();

		isSelected
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ShowInEditorMessage)" />: a request of an embedded editor to show its file selects
	/// the file in the tree.
	/// </summary>
	[AvaloniaTest]
	public async Task Receive_ShowInEditor_Selects_The_Object()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.Receive(new ShowInEditorMessage(file.Id));

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => viewModel.SelectedNode?.Model == file);

		// Assert
		viewModel.SelectedNode!.Model
			.Should()
			.BeSameAs(file);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ShowNoteMessage)" />: an object inside collapsed folders far down the tree, a file or
	/// an open folder whose file has a note too, is selected and opens its own note with the piece selected and focused.
	/// </summary>
	[AvaloniaTest]
	public void Receive_ShowNote_Opens_The_Note_Of_The_Object([Values] bool isFolder)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(note: [1]);

		FolderDto inner = ItemDtoFactory.CreateFolderDto(children: [file], note: [1]);

		FolderDto outer = ItemDtoFactory.CreateFolderDto(children: [inner], note: [1]);

		ExplorerItemDtoBase shown = isFolder ? inner : file;

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		// The tree builds no rows of the top level far from its view, nor the rows inside them.
		viewModel
			.Hierarchy
			.AddRange(ItemDtoFactory.CreateFileDtos(100));

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		// The markup resolves the reader of notes from the services of the running application, which a test has not, so every
		// note takes the same text.
		sut.Styles.Add(new Style(static x => x.OfType<NoteView>())
		{
			Setters =
			{
				new Setter(NoteView.NoteProperty, "a needle")
			}
		});

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		if (isFolder)
		{
			// The folder is open by then, with the row of its file built.
			viewModel.ShowObject(file.Id);

			Dispatcher
				.UIThread
				.RunJobs();
		}

		// Act
		viewModel.Receive(new ShowNoteMessage
		{
			ItemId = shown.Id,
			Length = 6,
			Start = 2
		});

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		NoteView note = sut
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single(static x => x.IsNoteOpen);

		note.NoteItem
			.Should()
			.BeSameAs(shown);

		note.GetNoteText().SelectedText
			.Should()
			.Be("needle");

		note.GetNoteText().IsFocused
			.Should()
			.BeTrue();

		viewModel.SelectedNode!.Model
			.Should()
			.BeSameAs(shown);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ShowProgressBarMessage)" />: an action that reports from a worker thread turns the
	/// buttons of the toolbar off until it ends.
	/// </summary>
	[AvaloniaTest]
	public async Task Receive_ShowProgressBar_From_A_Worker_Thread_Turns_The_Toolbar_Off_Until_The_Action_Ends()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Button addButton = sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(x => x.Command == viewModel.AddCommand);

		// Act
		await Task.Run(() => viewModel.Receive(new ShowProgressBarMessage(true)));

		Dispatcher
			.UIThread
			.RunJobs();

		bool[] duringAction = [addButton.IsEffectivelyEnabled, sut.MultipleSelectionSwitch.IsEffectivelyEnabled];

		await Task.Run(() => viewModel.Receive(new ShowProgressBarMessage(false)));

		Dispatcher
			.UIThread
			.RunJobs();

		bool[] afterAction = [addButton.IsEffectivelyEnabled, sut.MultipleSelectionSwitch.IsEffectivelyEnabled];

		// Assert
		duringAction
			.Should()
			.Equal(false, false);

		afterAction
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.RightSideSheetContent" />: the rows of the copy history that leaves the side sheet bind
	/// without an error.
	/// </summary>
	[AvaloniaTest]
	[TestCase(RightSideSheetContentKind.ExecutingFiles)]
	[TestCase(RightSideSheetContentKind.None)]
	public void RightSideSheetContent_Change_Binds_The_Leaving_Copy_History_Without_An_Error(RightSideSheetContentKind next)
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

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
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		int shownFiles = sut
			.GetVisualDescendants()
			.OfType<ListBoxItem>()
			.Count(static x => x.DataContext is FileDto);

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			viewModel.RightSideSheetContent = next;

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
	/// <see cref="EditorViewModel.RightSideSheetContent" />: the open menu of a file of the copy history that leaves the
	/// side sheet binds without an error.
	/// </summary>
	[AvaloniaTest]
	public void RightSideSheetContent_Change_Binds_The_Open_Menu_Of_A_Leaving_File_Without_An_Error()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		RecordingBindingLogSink log = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ICopyHistory copyHistory = Substitute.For<ICopyHistory>();

			WorkSession session = new();

			copyHistory
				.ItemIds
				.Returns(new ReadOnlyObservableCollection<Guid>([file.Id]));

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance(copyHistory);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = sut
			.GetVisualDescendants()
			.OfType<CopyHistoryView>()
			.Single()
			.GetVisualDescendants()
			.OfType<Grid>()
			.First(static x => x.DataContext is FileDto && x.ContextFlyout is LazyMenuFlyout);

		row
			.ContextFlyout!
			.ShowAt(row);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isMenuOpen = row
			.ContextFlyout!
			.IsOpen;

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			viewModel.RightSideSheetContent = RightSideSheetContentKind.None;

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
	/// <see cref="EditorViewModel.RightSideSheetContent" />: the header of the side sheet shows one button that clears the
	/// content, a bin for the copy history and a cross for the files open in the operating system.
	/// </summary>
	[AvaloniaTest]
	[TestCase(RightSideSheetContentKind.CopyHistory, MaterialIconKind.DeleteOutline)]
	[TestCase(RightSideSheetContentKind.ExecutingFiles, MaterialIconKind.Close)]
	public void RightSideSheetContent_Shows_Its_Own_Button_In_The_Header(RightSideSheetContentKind content, MaterialIconKind expected)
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		// Act
		viewModel.RightSideSheetContent = content;

		viewModel.IsRightSideSheetOpened = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		MaterialIconKind?[] icons = [.. sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Where(x => ReferenceEquals(x.Command, viewModel.ClearRightSideSheetCommand) && x.IsEffectivelyVisible)
			.SelectMany(static x => x.GetVisualDescendants().OfType<MaterialIcon>())
			.Select(static x => x.Kind)];

		icons
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="EditorWindow" />: the rows of folders and files bind without an error, also while the tree expands them and
	/// takes them back as it scrolls.
	/// </summary>
	[AvaloniaTest]
	public async Task Scroll_Of_A_Long_Tree_Binds_Every_Row_Without_An_Error()
	{
		// Arrange
		ExplorerItemDtoBase[] hierarchy =
		[
			.. Enumerable
				.Range(0, 50)
				.SelectMany(static _ =>
				{
					FolderDto folder = ItemDtoFactory.CreateFolderDto();

					foreach (FileDto child in ItemDtoFactory.CreateFileDtos(2))
					{
						child.Parent = folder;

						folder
							.Children
							.Add(child);
					}

					return new ExplorerItemDtoBase[] { folder, ItemDtoFactory.CreateFileDto() };
				})
		];

		RecordingBindingLogSink log = new();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.AddRange(hierarchy);

		EditorWindow sut = new(viewModel);

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			sut.Show();

			Dispatcher
				.UIThread
				.RunJobs();

			await viewModel
				.ExpandAllFoldersCommand
				.ExecuteAsync(null);

			Dispatcher
				.UIThread
				.RunJobs();

			ScrollViewer scroller = sut
				.GetVisualDescendants()
				.OfType<TreeView>()
				.Single()
				.FindDescendantOfType<ScrollViewer>()!;

			foreach (double share in (double[])[1.0, 0.5, 0.0])
			{
				scroller.Offset = new(0.0, scroller.Extent.Height * share);

				Dispatcher
					.UIThread
					.RunJobs();
			}

			sut.Close();
		}
		finally
		{
			Logger.Sink = previous;
		}

		// Assert
		log.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EditorWindow" />: the rows the tree takes back while it scrolls show the folders with their objects and
	/// the files with none.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Of_A_Long_Tree_Keeps_The_Objects_Of_Every_Folder()
	{
		// Arrange
		ExplorerItemDtoBase[] hierarchy =
		[
			.. Enumerable
				.Range(0, 50)
				.SelectMany(static _ =>
				{
					FolderDto folder = ItemDtoFactory.CreateFolderDto();

					foreach (FileDto child in ItemDtoFactory.CreateFileDtos(2))
					{
						child.Parent = folder;

						folder
							.Children
							.Add(child);
					}

					return new ExplorerItemDtoBase[] { folder, ItemDtoFactory.CreateFileDto() };
				})
		];

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.AddRange(hierarchy);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		ScrollViewer scroller = sut
			.GetVisualDescendants()
			.OfType<TreeView>()
			.Single()
			.FindDescendantOfType<ScrollViewer>()!;

		// Act
		foreach (double share in (double[])[1.0, 0.5, 0.0])
		{
			scroller.Offset = new(0.0, scroller.Extent.Height * share);

			Dispatcher
				.UIThread
				.RunJobs();
		}

		ShownItem[] shown =
		[
			.. sut
				.GetVisualDescendants()
				.OfType<Grid>()
				.Where(static x => x.IsEffectivelyVisible
					&& x.DataContext is ExplorerItemDtoBase
					&& x.ContextFlyout is LazyMenuFlyout)
				.Select(static x => new ShownItem((ExplorerItemDtoBase)x.DataContext!, x.FindAncestorOfType<TreeViewItem>()!.ItemCount))
		];

		// Assert
		shown
			.Should()
			.Contain(static x => x.Dto is FolderDto)
			.And
			.Contain(static x => x.Dto is FileDto)
			.And
			.OnlyContain(static x => x.Count == (x.Dto is FolderDto ? ((FolderDto)x.Dto).Children.Count : 0));
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowCopyHistoryCommand" />: the side sheet shows the list of the copy history that the
	/// window made.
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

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

		object? shown = sut
			.GetVisualDescendants()
			.OfType<CopyHistoryView>()
			.Single()
			.DataContext;

		CopyHistoryViewModel? list = viewModel.CopyHistoryList;

		// Assert
		shown
			.Should()
			.NotBeNull()
			.And
			.BeSameAs(list);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowExecutingFilesCommand" />: the side sheet shows the list of the executing files and
	/// not the copy history.
	/// </summary>
	[AvaloniaTest]
	public void ShowExecutingFilesCommand_Shows_The_List_Of_The_Executing_Files()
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

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel
			.ShowExecutingFilesCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Control[] shown =
		[
			.. sut
				.GetVisualDescendants()
				.OfType<Control>()
				.Where(x => x is ExecutingFilesView or CopyHistoryView)
		];

		// Assert
		shown
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ExecutingFilesView>();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFavorites" />: the rows of the copy history that the side sheet shows bind without an
	/// error while the editor switches to the favorites.
	/// </summary>
	[AvaloniaTest]
	public void ShowFavorites_Binds_The_Shown_Copy_History_Without_An_Error()
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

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
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel
			.ShowCopyHistoryCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		int shownFiles = sut
			.GetVisualDescendants()
			.OfType<ListBoxItem>()
			.Count(static x => x.DataContext is FileDto);

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			viewModel.ShowFavorites();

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
	/// <see cref="EditorViewModel.ShowInListCommand" />: a file chosen in the list of the executing files is selected in the
	/// tree.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowInListCommand_Selects_The_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel
			.ShowInListCommand
			.Execute(file.Id);

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => viewModel.SelectedNode?.Model == file);

		// Assert
		viewModel.SelectedNode!.Model
			.Should()
			.BeSameAs(file);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: one show builds the row of an object inside collapsed folders far down the
	/// tree, brings it into view, selects it and highlights it.
	/// </summary>
	[AvaloniaTest]
	public void ShowObject_Brings_An_Object_Inside_Collapsed_Folders_Far_Down_Into_View()
	{
		// Arrange
		FakeTimeProvider time = new();

		FolderDto outer = ItemDtoFactory.CreateFolderDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		inner.Parent = outer;

		outer
			.Children
			.Add(inner);

		file.Parent = inner;

		inner
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		// The tree builds no rows of the top level far from its view, nor the rows inside them.
		viewModel
			.Hierarchy
			.AddRange(ItemDtoFactory.CreateFileDtos(100));

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		// The pause before the highlight follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetLogicalDescendants().OfType<TreeView>().Single())
			.OfType<ExplorerItemSignalsBehavior>()
			.Single()
			.TimeProvider = time;

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.ShowObject(file.Id);

		time.RunJobsFor(PastThePause);

		bool[] states =
		[
			sut.FindTreeItem(file) is { IsSelected: true },
			IsInView(sut, file),
			IsHighlighted(sut, file, inner)
		];

		// Assert
		states
			.Should()
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: an object far down the tree is brought into view.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowObject_Brings_The_Object_Into_View()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(100)];

		FileDto shown = files[90];

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(1000.0);

		viewModel
			.Hierarchy
			.AddRange(files);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.ShowObject(shown.Id);

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => viewModel.SelectedNode?.Model == shown);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isShown = sut.FindTreeItem(shown) is { IsEffectivelyVisible: true };

		// Assert
		isShown
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: the collapsed folders of an object are shown expanded and saved so.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowObject_Expands_The_Collapsed_Folders_Of_The_Object()
	{
		// Arrange
		FolderDto outer = ItemDtoFactory.CreateFolderDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		inner.Parent = outer;

		outer
			.Children
			.Add(inner);

		file.Parent = inner;

		inner
			.Children
			.Add(file);

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.ShowObject(file.Id);

		Dispatcher
			.UIThread
			.RunJobs();

		bool[] states =
		[
			sut.FindTreeItem(outer) is { IsExpanded: true },
			sut.FindTreeItem(inner) is { IsExpanded: true },
			sut.FindTreeItem(file) is { IsEffectivelyVisible: true }
		];

		// Assert
		states
			.Should()
			.OnlyContain(static x => x);

		await propertyWriter
			.Received(1)
			.UpdateIsExpandedAsync(outer.Id, true);

		await propertyWriter
			.Received(1)
			.UpdateIsExpandedAsync(inner.Id, true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: an object inside nested folders is highlighted in its own place
	/// of the tree.
	/// </summary>
	[AvaloniaTest]
	public void ShowObject_Highlights_An_Object_Inside_Nested_Folders()
	{
		// Arrange
		FakeTimeProvider time = new();

		FolderDto outer = ItemDtoFactory.CreateFolderDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		inner.Parent = outer;

		outer
			.Children
			.Add(inner);

		file.Parent = inner;

		inner
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			// Expanded before the tree shows them, so the item of the file is there to compare.
			session.SetExpanded(outer.Id, true);

			session.SetExpanded(inner.Id, true);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		// The pause before the highlight follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetLogicalDescendants().OfType<TreeView>().Single())
			.OfType<ExplorerItemSignalsBehavior>()
			.Single()
			.TimeProvider = time;

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem item = sut.FindTreeItem(file)!;

		IBrush? background = item.Background;

		// Act
		viewModel.ShowObject(file.Id);

		time.RunJobsFor(PastThePause);

		IBrush? highlight = item.Background;

		// Assert
		highlight
			.Should()
			.NotBeSameAs(background);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: the shown object is highlighted in the tree.
	/// </summary>
	[AvaloniaTest]
	public void ShowObject_Highlights_The_Object_In_The_Tree()
	{
		// Arrange
		FakeTimeProvider time = new();

		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(file);

		EditorWindow sut = new(viewModel);

		// The pause before the highlight follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetLogicalDescendants().OfType<TreeView>().Single())
			.OfType<ExplorerItemSignalsBehavior>()
			.Single()
			.TimeProvider = time;

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TreeViewItem item = sut.FindTreeItem(file)!;

		IBrush? background = item.Background;

		// Act
		viewModel.ShowObject(file.Id);

		time.RunJobsFor(PastThePause);

		IBrush? highlight = item.Background;

		// Assert
		highlight
			.Should()
			.NotBeSameAs(background);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: a file inside collapsed folders stays selected, as its row is built
	/// before the selection.
	/// </summary>
	[AvaloniaTest]
	public void ShowObject_Selects_A_File_Inside_Collapsed_Folders()
	{
		// Arrange
		FakeTimeProvider time = new();

		FolderDto outer = ItemDtoFactory.CreateFolderDto();

		FolderDto inner = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		inner.Parent = outer;

		outer
			.Children
			.Add(inner);

		file.Parent = inner;

		inner
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		viewModel
			.Hierarchy
			.Add(outer);

		EditorWindow sut = new(viewModel);

		// The pause before the highlight follows the clock of the test.
		Interaction
			.GetBehaviors(sut.GetLogicalDescendants().OfType<TreeView>().Single())
			.OfType<ExplorerItemSignalsBehavior>()
			.Single()
			.TimeProvider = time;

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel.ShowObject(file.Id);

		// The highlight comes after the selection, so a selection the tree drops is gone by then.
		time.RunJobsFor(PastThePause);

		bool[] states =
		[
			viewModel.SelectedNode?.Model == file,
			sut.FindTreeItem(file) is { IsSelected: true }
		];

		// Assert
		states
			.Should()
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="EditorWindow" />: the wheel at the end of a long note leaves the tree under the note in its place.
	/// </summary>
	[AvaloniaTest]
	public void Wheel_At_The_End_Of_A_Note_Leaves_The_Tree_In_Place()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(note: [1]);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel viewModel = mock.Create<EditorViewModel>();

		// The launcher gives every editor window the width of its navigation column.
		viewModel.SetDefaultNavigationColumnWidth(600.0);

		viewModel
			.Hierarchy
			.AddRange([file, .. ItemDtoFactory.CreateFileDtos(50)]);

		EditorWindow sut = new(viewModel)
		{
			Height = 700.0,
			Width = 1000.0
		};

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Grid row = sut.FindTreeRow(file)!;

		NoteView note = row
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		// The markup resolves the reader of notes from the services of the running application, which a test has not.
		note.Note = string.Concat(Enumerable.Repeat("line\n", 100));

		note.OpenNote();

		ScrollViewer noteScroller = note
			.GetNoteText()
			.FindAncestorOfType<ScrollViewer>()!;

		noteScroller.ScrollToEnd();

		Dispatcher
			.UIThread
			.RunJobs();

		ScrollViewer treeScroller = row.FindAncestorOfType<ScrollViewer>()!;

		// Act
		sut.MouseWheel(sut.CenterOf(noteScroller), new(0.0, -1.0));

		// Assert
		treeScroller.Extent.Height
			.Should()
			.BeGreaterThan(treeScroller.Viewport.Height);

		treeScroller.Offset.Y
			.Should()
			.Be(0.0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the settings of an editor window with a navigation column of a width.
	/// </summary>
	private static EditorWindowSettings CreateWindowSettings(double navigationColumnWidth)
	{
		return new()
		{
			IsReadOnly = false,
			IsTopmost = false,
			NavigationColumnWidth = navigationColumnWidth,
			Size = new(1000, 600),
			WindowState = WindowShowState.Normal,
			X = 0,
			Y = 0
		};
	}

	/// <summary>
	/// Returns the search box of the content search in a window.
	/// </summary>
	private static TextBox FindContentSearchBox(EditorWindow window) => FindContentSearchView(window).ContentSearchInput;

	/// <summary>
	/// Returns the content search of a window.
	/// </summary>
	private static ContentSearchView FindContentSearchView(EditorWindow window)
	{
		return window
			.GetVisualDescendants()
			.OfType<ContentSearchView>()
			.Single();
	}

	/// <summary>
	/// Returns the column of the tree in a window.
	/// </summary>
	private static ColumnDefinition FindNavigationColumn(EditorWindow window)
	{
		return window
			.GetVisualDescendants()
			.OfType<TreeView>()
			.First()
			.FindAncestorOfType<Grid>()!
			.ColumnDefinitions[0];
	}

	/// <summary>
	/// <c>True</c> while the row of an object is highlighted: its background differs from that of the row of another
	/// object.
	/// </summary>
	private static bool IsHighlighted(
		EditorWindow window,
		ExplorerItemDtoBase dto,
		ExplorerItemDtoBase other)
	{
		return window.FindTreeItem(dto) is { } item
			&& window.FindTreeItem(other) is { } otherItem
			&& !ReferenceEquals(item.Background, otherItem.Background);
	}

	/// <summary>
	/// <c>True</c> while the row of an object lies wholly in the visible part of the tree.
	/// </summary>
	private static bool IsInView(EditorWindow window, ExplorerItemDtoBase dto)
	{
		return window.FindTreeRow(dto) is { } row
			&& row.FindAncestorOfType<TreeView>() is { } tree
			&& row.TranslatePoint(default, tree) is { } point
			&& point.Y >= 0.0
			&& point.Y + row.Bounds.Height <= tree.Bounds.Height;
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// An object the tree shows with the number of the items under its row.
	/// </summary>
	/// <param name="Dto">Object of the row.</param>
	/// <param name="Count">Number of the items of the row of the tree.</param>
	private sealed record ShownItem(ExplorerItemDtoBase Dto, int Count);
	#endregion
}
