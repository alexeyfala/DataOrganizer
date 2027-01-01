using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.FileContents.Services;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Messages;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.AppInstance.Messages;
using DataOrganizer.Infrastructure.AppUpdates.Messages;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Messages;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Infrastructure.UnitTests.Settings.TestHelpers.Factories;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Security.Messages;
using DataOrganizer.Security.Services;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Services;
using DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.TestHelpers.Factories;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Extensions;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.ContentSearch;
using DataOrganizer.UI.ViewModels.Hierarchy;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Windows;
using DataOrganizer.Workflows.AppLifecycle.Services;
using DataOrganizer.Workflows.HierarchyExchange.Dto;
using DataOrganizer.Workflows.HierarchyExchange.Enums;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using DataOrganizer.Workflows.HierarchyExchange.Services;
using DataOrganizer.Workflows.HierarchyScenarios.Interfaces;
using DataOrganizer.Workflows.HierarchyScenarios.Services;
using DynamicData.Binding;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.Windows;

/// <summary>
/// Tests of <see cref="EditorViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class EditorViewModelTests
{
	#region Data
	/// <summary>
	/// Time longer than the pause after which a changed search is applied.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="EditorViewModel.AddCommand" />: the dialog is headed by the folder the object goes to, or by the main
	/// list when the command is given no folder.
	/// </summary>
	[Test]
	public async Task AddCommand_Heads_The_Dialog_With_The_Target_Folder([Values] bool toFolder)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IDialogService dialogService = Substitute.For<IDialogService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dialogService);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.AddCommand
			.ExecuteAsync(toFolder ? folder : null);

		// Assert
		await dialogService
			.Received(1)
			.ShowEntityCreationAsync(toFolder ? folder.Name : null);
	}

	/// <summary>
	/// <see cref="EditorViewModel.AddCoreAsync" />: the search is cleared once an object is added, and kept when nothing is
	/// added.
	/// </summary>
	[Test]
	public async Task AddCoreAsync_Clears_The_Search_Once_The_Object_Is_Added([Values] bool isAdded)
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.AddAsync(
					Arg.Any<string>(),
					Arg.Any<EntityKind>(),
					Arg.Any<FolderDto>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(isAdded ? ItemDtoFactory.CreateFileDto() : null);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.Search.Text = "needle";

		time.Advance(PastThePause);

		// Act
		_ = await sut.AddCoreAsync(
			"name",
			EntityKind.File,
			parent: null);

		// Assert
		sut.Search.Query
			.Should()
			.Be(isAdded ? null : TextQueryFactory.CreateTextQuery("needle"));
	}

	/// <summary>
	/// <see cref="EditorViewModel.AddCoreAsync" />: delegates to the hierarchy editor and, on success, refreshes the object count.
	/// </summary>
	[Test]
	public async Task AddCoreAsync_Delegates_To_Hierarchy_Editor([Values] EntityKind type, [Values] bool hasParent)
	{
		// Arrange
		IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

		ExplorerItemDtoBase created = Substitute.For<ExplorerItemDtoBase>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			hierarchyEditor
				.AddAsync(
					Arg.Any<string>(),
					Arg.Any<EntityKind>(),
					Arg.Any<FolderDto>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(created);

			builder.RegisterInstance(hierarchyEditor);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		FolderDto? parent = hasParent ? ItemDtoFactory.CreateFolderDto() : null;

		string name = RandomString.Create(10);

		// Act
		ExplorerItemDtoBase? entity = await sut.AddCoreAsync(name, type, parent);

		// Assert
		entity
			.Should()
			.BeSameAs(created);

		await hierarchyEditor.Received(1).AddAsync(
			name,
			type,
			parent,
			sut.Hierarchy);

		sut.HierarchySummary
			.Should()
			.NotBeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.AddCoreAsync" />: the checks of the folder are brought in line with what it holds once an
	/// object is added to it.
	/// </summary>
	[Test]
	public async Task AddCoreAsync_Refreshes_The_Checks_Of_The_Folder([Values] bool isAdded)
	{
		// Arrange
		FolderDto parent = ItemDtoFactory.CreateFolderDto();

		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.AddAsync(
					Arg.Any<string>(),
					Arg.Any<EntityKind>(),
					parent,
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(isAdded ? ItemDtoFactory.CreateFileDto() : null);

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance(hierarchyEditor);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		_ = await sut.AddCoreAsync(
			"name",
			EntityKind.File,
			parent);

		// Assert
		checkMarks
			.Received(isAdded ? 1 : 0)
			.Refresh(parent);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ChangePasswordAsync" />: open files are closed and the folder password is changed.
	/// </summary>
	[Test]
	public async Task ChangePasswordAsync_Closes_Open_Files_And_Changes_The_Password()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true)];

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.AddRange(editingFiles.Concat(executingFiles));

		IFolderProtection folderProtection = Substitute.For<IFolderProtection>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(folderProtection);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ChangePasswordAsync(folder);

		// Assert
		editingFiles
			.Should()
			.OnlyContain(x => !x.IsEditing);

		executingFiles
			.Should()
			.OnlyContain(x => !x.IsExecuting);

		await folderProtection
			.Received(1)
			.ChangePasswordAsync(Arg.Any<FolderDto>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ChangePasswordCommand" /> CanExecute: only the password of a password keeper changes, and
	/// not in read-only mode.
	/// </summary>
	[Test]
	[TestCase(true, false, ExpectedResult = true)]
	[TestCase(false, false, ExpectedResult = false)]
	[TestCase(true, true, ExpectedResult = false)]
	public bool ChangePasswordCommand_CanExecute_Allows_Only_A_Password_Keeper(bool isKeeper, bool isReadOnly)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		if (isKeeper)
		{
			folder.EncryptedDek = RandomValues.CreateBytes(10);
		}

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		return sut
			.ChangePasswordCommand
			.CanExecute(folder);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ClearRightSideSheetCommand" />: an empty copy history is not worth a question.
	/// </summary>
	[Test]
	public async Task ClearRightSideSheetCommand_Asks_Nothing_For_An_Empty_Copy_History()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		// Act
		await sut
			.ClearRightSideSheetCommand
			.ExecuteAsync(null);

		// Assert
		await confirmationPrompt
			.DidNotReceive()
			.RequestYesCancelAsync(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ClearRightSideSheetCommand" />: the copy history is cleared on the UI thread when the
	/// question is answered there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task ClearRightSideSheetCommand_Clears_The_Copy_History_On_The_UI_Thread()
	{
		// Arrange
		List<bool> clearedOnUiThread = [];

		TaskCompletionSource<bool> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			// The question is answered on the UI thread once the test closes it.
			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(answer.Task);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		CopyHistory copyHistory = mock.Create<CopyHistory>();

		copyHistory.Add(ItemDtoFactory.CreateFileDto(), showAtOnce: false);

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		INotifyCollectionChanged itemIds = copyHistory.ItemIds;

		itemIds.CollectionChanged += (_, _) => clearedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task clearing = sut
			.ClearRightSideSheetCommand
			.ExecuteAsync(null);

		answer.SetResult(true);

		await clearing;

		// Assert
		clearedOnUiThread
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ClearRightSideSheetCommand" />: the copy history and the list that shows it are emptied
	/// only when the clear is confirmed.
	/// </summary>
	[AvaloniaTest]
	public async Task ClearRightSideSheetCommand_Clears_The_Copy_History_Only_When_Confirmed([Values] bool isConfirmed)
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(2)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(isConfirmed);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WeakReferenceMessenger>()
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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		CopyHistory copyHistory = mock.Create<CopyHistory>();

		sut
			.Hierarchy
			.AddRange(files);

		copyHistory.Add(files[1], showAtOnce: false);

		copyHistory.Add(files[0], showAtOnce: false);

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		CopyHistoryViewModel copyHistoryList = sut.CopyHistoryList!;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		await sut
			.ClearRightSideSheetCommand
			.ExecuteAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		copyHistory.ItemIds.Count
			.Should()
			.Be(isConfirmed ? 0 : files.Length);

		copyHistoryList.Items.Count
			.Should()
			.Be(isConfirmed ? 0 : files.Length);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ClearRightSideSheetCommand" />: the files open in the operating system are closed on the
	/// UI thread when the question is answered there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task ClearRightSideSheetCommand_Closes_The_Executing_Files_On_The_UI_Thread()
	{
		// Arrange
		List<bool> closedOnUiThread = [];

		TaskCompletionSource<bool> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IExecutingFiles executingFiles = Substitute.For<IExecutingFiles>();

			// The question is answered on the UI thread once the test closes it.
			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(answer.Task);

			executingFiles
				.Files
				.Returns(new ReadOnlyObservableCollection<FileDto>([ItemDtoFactory.CreateFileDto()]));

			executingFiles
				.When(x => x.Close(Arg.Any<FileDto>()))
				.Do(_ => closedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(executingFiles);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.ShowExecutingFilesCommand
			.Execute(null);

		// Act
		Task clearing = sut
			.ClearRightSideSheetCommand
			.ExecuteAsync(null);

		answer.SetResult(true);

		await clearing;

		// Assert
		closedOnUiThread
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ClearRightSideSheetCommand" />: a refused question leaves the files open in the operating
	/// system, whose programs may hold unsaved work.
	/// </summary>
	[Test]
	public async Task ClearRightSideSheetCommand_Keeps_The_Executing_Files_When_Refused()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		IExecutingFiles executingFiles = Substitute.For<IExecutingFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(false);

			executingFiles
				.Files
				.Returns(new ReadOnlyObservableCollection<FileDto>([ItemDtoFactory.CreateFileDto()]));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(executingFiles);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.ShowExecutingFilesCommand
			.Execute(null);

		// Act
		await sut
			.ClearRightSideSheetCommand
			.ExecuteAsync(null);

		// Assert
		await confirmationPrompt
			.Received(1)
			.RequestYesCancelAsync(Arg.Any<string>());

		executingFiles
			.DidNotReceive()
			.Close(Arg.Any<FileDto>());
	}

	/// <summary>
	/// <see cref="ViewModelBase.CloseExecutingFile" />: the file is removed from executing files, unmarked, and closed in the engine.
	/// </summary>
	[Test]
	public async Task CloseExecutingFile_Closes_File()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto.IsExecuting = true;

		IExecutionEngine engine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			engine
				.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
				.Returns(true);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		await mock
			.Create<IFileExecutor>()
			.ExecuteAsync(new ExecuteFileParameters
			{
				Contents = [],
				File = dto,
				IsReadOnly = false
			});

		// Act
		sut.CloseExecutingFile(dto);

		// Assert
		sut.ExecutingFiles
			.Should()
			.NotContain(dto);

		dto.IsExecuting
			.Should()
			.BeFalse();

		await engine
			.Received(1)
			.CloseAsync(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.CloseOpenedFileCommand" />: closing a file open in the editor closes its tab.
	/// </summary>
	[Test]
	public void CloseOpenedFileCommand_Closes_The_Tab_Of_An_Edited_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.EditingFiles
			.OpenInEditor(file);

		// Act
		sut
			.CloseOpenedFileCommand
			.Execute(file);

		// Assert
		sut.EditingFiles.Items
			.Should()
			.BeEmpty();

		file.IsEditing
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.CopyContentByContextMenuCommand" />: a copy that ends after the window is closed does not
	/// fail.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyContentByContextMenuCommand_Does_Not_Fail_When_The_Copy_Ends_After_Dispose()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		TaskCompletionSource<bool> copied = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentCopier contentCopier = Substitute.For<IContentCopier>();

			contentCopier
				.CopyAsync(file, Arg.Any<bool>())
				.Returns(copied.Task);

			builder.RegisterInstance(contentCopier);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(file);

		Task copy = sut
			.CopyContentByContextMenuCommand
			.ExecuteAsync(file);

		sut.Dispose();

		// Act
		copied.SetResult(true);

		// Assert
		Func<Task> act = () => copy;

		await act
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="EditorViewModel.CopyContentByContextMenuCommand" />: a file copied again moves to the top of the copy
	/// history without a second entry.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyContentByContextMenuCommand_Moves_The_File_To_The_Top_Of_The_Copy_History()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(2)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileTextCopier fileTextCopier = Substitute.For<IFileTextCopier>();

			dbAccess
				.ExistsAsync(files[1].Id)
				.Returns(true);

			fileTextCopier
				.CopyAsync(files[1], Arg.Any<string>())
				.Returns(FileTextStatus.Text);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileTextCopier);

			builder
				.RegisterType<ContentCopier>()
				.As<IContentCopier>();

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		CopyHistory copyHistory = mock.Create<CopyHistory>();

		sut
			.Hierarchy
			.AddRange(files);

		copyHistory.Add(files[1], showAtOnce: false);

		copyHistory.Add(files[0], showAtOnce: false);

		// Act
		await sut
			.CopyContentByContextMenuCommand
			.ExecuteAsync(files[1]);

		// Assert
		copyHistory.ItemIds
			.Should()
			.Equal(files[1].Id, files[0].Id);
	}

	/// <summary>
	/// <see cref="EditorViewModel.CopyContentByContextMenuCommand" />: the copied file shows at once in the open copy
	/// history.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyContentByContextMenuCommand_Shows_The_File_In_The_Open_Copy_History()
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
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WeakReferenceMessenger>()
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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(file);

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		CopyHistoryViewModel copyHistory = sut.CopyHistoryList!;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		await sut
			.CopyContentByContextMenuCommand
			.ExecuteAsync(file);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		copyHistory.Items
			.Should()
			.Equal(file);
	}

	/// <summary>
	/// <see cref="ViewModelBase.CopyHistoryItemIds" />: the window counts the files of the copy history.
	/// </summary>
	[Test]
	public void CopyHistoryItemIds_Lists_The_Copy_History()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		mock
			.Create<CopyHistory>()
			.Add(file, showAtOnce: false);

		// Assert
		sut.CopyHistoryItemIds
			.Should()
			.Equal(file.Id);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DecryptFolderAsync" />: open files are closed and the folder is decrypted.
	/// </summary>
	[Test]
	public async Task DecryptFolderAsync_Closes_Open_Files_And_Decrypts_The_Folder()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true)];

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.AddRange(editingFiles.Concat(executingFiles));

		IFolderProtection folderProtection = Substitute.For<IFolderProtection>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(folderProtection);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.DecryptFolderAsync(folder);

		// Assert
		editingFiles
			.Should()
			.OnlyContain(x => !x.IsEditing);

		executingFiles
			.Should()
			.OnlyContain(x => !x.IsExecuting);

		// Every file of the folder is decrypted, the closed ones too.
		await folderProtection
			.Received(1)
			.DecryptFolderAsync(folder, Arg.Is<FileDto[]>(x => x.ToHashSet().SetEquals(editingFiles.Concat(executingFiles))));
	}

	/// <summary>
	/// <see cref="EditorViewModel.DecryptFolderCommand" /> CanExecute: only an encrypted password keeper whose children are
	/// all encrypted is decrypted, and not in read-only mode.
	/// </summary>
	[Test]
	[TestCase(true, EncryptionStatus.Encrypted, false, ExpectedResult = true)]
	[TestCase(true, EncryptionStatus.Decrypted, false, ExpectedResult = false)]
	[TestCase(false, EncryptionStatus.Encrypted, false, ExpectedResult = false)]
	[TestCase(true, EncryptionStatus.Encrypted, true, ExpectedResult = false)]
	public bool DecryptFolderCommand_CanExecute_Allows_Only_A_Keeper_With_Encrypted_Children(
		bool isKeeper,
		EncryptionStatus childStatus,
		bool isReadOnly)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		FileDto child = ItemDtoFactory.CreateFileDto(encryptionStatus: childStatus);

		child.Parent = folder;

		folder
			.Children
			.Add(child);

		if (isKeeper)
		{
			folder.EncryptedDek = RandomValues.CreateBytes(10);
		}

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		return sut
			.DecryptFolderCommand
			.CanExecute(folder);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: in the multiple selection mode the toolbar deletes the checked objects
	/// that lie in no checked folder, after one question that is answered yes.
	/// </summary>
	[Test]
	public async Task DeleteCommand_In_The_Multiple_Selection_Deletes_The_Checked_Objects_Once_Confirmed([Values] bool isConfirmed)
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.AddRange([first, second]);

			ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			checkMarks
				.GetTopmostChecked(session.Hierarchy)
				.Returns([first, second]);

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(isConfirmed);

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(deletion);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.DeleteCommand
			.ExecuteAsync(null);

		// Assert
		await deletion.Received(isConfirmed ? 1 : 0).DeleteManyAsync(
			Arg.Is<IReadOnlyList<ExplorerItemDtoBase>>(x => x.SequenceEqual(new ExplorerItemDtoBase[] { first, second })),
			sut.Hierarchy);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: in the multiple selection mode the toolbar deletes only while an object
	/// is checked, whatever row is selected.
	/// </summary>
	[Test]
	public void DeleteCommand_In_The_Multiple_Selection_Needs_A_Checked_Object([Values] bool hasChecked)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(file);

			ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

			checkMarks
				.GetTopmostChecked(session.Hierarchy)
				.Returns(hasChecked ? [file] : []);

			builder.RegisterInstance(checkMarks);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		// Act
		bool canExecute = sut
			.DeleteCommand
			.CanExecute(null);

		// Assert
		canExecute
			.Should()
			.Be(hasChecked);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: in the multiple selection mode the folders of the deleted objects are
	/// brought in line with what is left in them.
	/// </summary>
	[Test]
	public async Task DeleteCommand_In_The_Multiple_Selection_Refreshes_The_Folders_Of_The_Deleted_Objects()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [file]);

		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(folder);

			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

			checkMarks
				.GetTopmostChecked(session.Hierarchy)
				.Returns([file]);

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			deletion
				.DeleteManyAsync(
					Arg.Any<IReadOnlyList<ExplorerItemDtoBase>>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns([file]);

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(deletion);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.DeleteCommand
			.ExecuteAsync(null);

		// Assert
		checkMarks
			.Received(1)
			.Refresh(folder);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: in the multiple selection mode a deletion refreshes the command that
	/// hides everything, as the deleted objects may be the last ones shown.
	/// </summary>
	[Test]
	public async Task DeleteCommand_In_The_Multiple_Selection_Refreshes_The_Hide_All_Command()
	{
		// Arrange
		bool isRefreshed = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FileDto file = ItemDtoFactory.CreateFileDto();

			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(file);

			ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

			checkMarks
				.GetTopmostChecked(session.Hierarchy)
				.Returns([file]);

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			deletion
				.DeleteManyAsync(
					Arg.Any<IReadOnlyList<ExplorerItemDtoBase>>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns([file]);

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(deletion);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.HideAllFileContentsCommand.CanExecuteChanged += (_, _) => isRefreshed = true;

		// Act
		await sut
			.DeleteCommand
			.ExecuteAsync(null);

		// Assert
		isRefreshed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: in the multiple selection mode the menu of a row deletes only its
	/// object, not the checked ones.
	/// </summary>
	[Test]
	public async Task DeleteCommand_With_An_Object_In_The_Multiple_Selection_Deletes_Only_It()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(file);

			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(deletion);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.DeleteCommand
			.ExecuteAsync(file);

		// Assert
		await deletion
			.Received(1)
			.DeleteAsync(file, sut.Hierarchy);

		await deletion
			.DidNotReceive()
			.DeleteManyAsync(
				Arg.Any<IReadOnlyList<ExplorerItemDtoBase>>(),
				Arg.Any<Collection<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCommand" />: without an object the command runs only while a row of the tree is
	/// selected.
	/// </summary>
	[Test]
	public void DeleteCommand_Without_An_Object_Needs_A_Selected_Row()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(ItemDtoFactory.CreateFileDto());

		bool canRunUnselected = sut
			.DeleteCommand
			.CanExecute(null);

		// Act
		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		// Assert
		canRunUnselected
			.Should()
			.BeFalse();

		sut.DeleteCommand.CanExecute(null)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: on success the deleted file is closed and removed from executing files.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Closes_File_On_Success()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(isExecuting: true);

		IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IExecutionEngine engine = Substitute.For<IExecutionEngine>();

			engine
				.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
				.Returns(true);

			hierarchyEditor
				.DeleteAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(true);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<DeletionScenario>()
				.As<IDeletionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		await mock
			.Create<IFileExecutor>()
			.ExecuteAsync(new ExecuteFileParameters
			{
				Contents = [],
				File = file,
				IsReadOnly = false
			});

		// Act
		bool result = await sut.DeleteCoreAsync(file);

		// Assert
		result
			.Should()
			.BeTrue();

		sut.ExecutingFiles
			.Should()
			.NotContain(file);

		file.IsExecuting
			.Should()
			.BeFalse();

		await hierarchyEditor.Received(1).DeleteAsync(
			file,
			sut.Hierarchy);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: every file of a deleted folder's subtree is closed in the editor and in the
	/// operating system.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Closes_The_Files_Of_A_Deleted_Folder()
	{
		// Arrange
		FileDto editingFile = ItemDtoFactory.CreateFileDto(isEditing: true);

		FileDto executingFile = ItemDtoFactory.CreateFileDto(isExecuting: true);

		FolderDto subfolder = ItemDtoFactory.CreateFolderDto();

		subfolder
			.Children
			.Add(editingFile);

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.Add(executingFile);

		folder
			.Children
			.Add(subfolder);

		IExecutionEngine executionEngine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			executionEngine
				.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
				.Returns(true);

			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(true);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(executionEngine);

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<DeletionScenario>()
				.As<IDeletionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		await mock
			.Create<IFileExecutor>()
			.ExecuteAsync(new ExecuteFileParameters
			{
				Contents = [],
				File = executingFile,
				IsReadOnly = false
			});

		// Act
		bool result = await sut.DeleteCoreAsync(folder);

		// Assert
		result
			.Should()
			.BeTrue();

		editingFile.IsEditing
			.Should()
			.BeFalse();

		executingFile.IsExecuting
			.Should()
			.BeFalse();

		sut.ExecutingFiles
			.Should()
			.NotContain(executingFile);

		await executionEngine
			.Received(1)
			.CloseAsync(executingFile.Id);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: a deletion counts the objects of the tree again.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Counts_The_Objects_Again()
	{
		// Arrange
		FileDto deleted = ItemDtoFactory.CreateFileDto();

		FileDto kept = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			// The editor takes the object out of the tree, as the real one does.
			hierarchyEditor
				.DeleteAsync(
					deleted,
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(x => Task.FromResult(x
					.ArgAt<Collection<ExplorerItemDtoBase>>(1)
					.Remove(deleted)));

			WorkSession session = new();

			session
				.Hierarchy
				.AddRange([deleted, kept]);

			builder.RegisterInstance(hierarchyEditor);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<DeletionScenario>()
				.As<IDeletionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.DeleteCoreAsync(deleted);

		// Assert
		sut.HierarchySummary
			.Should()
			.Be(new ExplorerItemDtoBase[] { kept }.GetCount().AsString());
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: when the editor reports failure the file is left open.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Keeps_File_When_Editor_Fails()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(isExecuting: true);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IExecutionEngine engine = Substitute.For<IExecutionEngine>();

			engine
				.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
				.Returns(true);

			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(false);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<DeletionScenario>()
				.As<IDeletionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		await mock
			.Create<IFileExecutor>()
			.ExecuteAsync(new ExecuteFileParameters
			{
				Contents = [],
				File = file,
				IsReadOnly = false
			});

		// Act
		bool result = await sut.DeleteCoreAsync(file);

		// Assert
		result
			.Should()
			.BeFalse();

		sut.ExecutingFiles
			.Should()
			.Contain(file);

		file.IsExecuting
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: the checks of the folder are brought in line with what it holds once an
	/// object of it is deleted.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Refreshes_The_Checks_Of_The_Folder([Values] bool isDeleted)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		FolderDto parent = ItemDtoFactory.CreateFolderDto(children: [file]);

		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

			deletion
				.DeleteAsync(
					file,
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(isDeleted);

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance(deletion);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		_ = await sut.DeleteCoreAsync(file);

		// Assert
		checkMarks
			.Received(isDeleted ? 1 : 0)
			.Refresh(parent);
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: a deletion refreshes the command that hides everything, as the deleted
	/// object may be the last one shown.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Refreshes_The_Hide_All_Command()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		bool isRefreshed = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDeletionScenario deletion = Substitute.For<IDeletionScenario>();

			deletion
				.DeleteAsync(
					file,
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(true);

			builder.RegisterInstance(deletion);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.HideAllFileContentsCommand.CanExecuteChanged += (_, _) => isRefreshed = true;

		// Act
		_ = await sut.DeleteCoreAsync(file);

		// Assert
		isRefreshed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.DeleteCoreAsync" />: every file of a deleted folder's subtree leaves the copy history.
	/// </summary>
	[Test]
	public async Task DeleteCoreAsync_Removes_The_Files_Of_A_Deleted_Folder_From_The_Copy_History()
	{
		// Arrange
		FileDto nestedFile = ItemDtoFactory.CreateFileDto();

		FileDto keptFile = ItemDtoFactory.CreateFileDto();

		FolderDto subfolder = ItemDtoFactory.CreateFolderDto();

		subfolder
			.Children
			.Add(nestedFile);

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.Add(subfolder);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(true);

			builder.RegisterInstance(hierarchyEditor);

			builder
				.RegisterType<CopyHistory>()
				.AsSelf()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<DeletionScenario>()
				.As<IDeletionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		CopyHistory copyHistory = mock.Create<CopyHistory>();

		copyHistory.Add(nestedFile, showAtOnce: false);

		copyHistory.Add(keptFile, showAtOnce: false);

		// Act
		bool result = await sut.DeleteCoreAsync(folder);

		// Assert
		result
			.Should()
			.BeTrue();

		copyHistory.ItemIds
			.Should()
			.Equal(keptFile.Id);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the editor disposes its content search.
	/// </summary>
	[Test]
	public void Dispose_Disposes_The_Content_Search()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		ContentSearchViewModel contentSearch = sut.ContentSearch;

		// Act
		sut.Dispose();

		// Assert
		contentSearch.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the editor disposes the rows of its tree.
	/// </summary>
	[Test]
	public void Dispose_Disposes_The_Rows_Of_The_Tree()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([ItemDtoFactory.CreateFolderDto(), ItemDtoFactory.CreateFileDto()]);

		ExplorerNodeViewModelBase[] rows = [.. sut.ShownNodes];

		// Act
		sut.Dispose();

		// Assert
		rows
			.Should()
			.HaveCount(2)
			.And
			.OnlyContain(static x => x.IsDisposed);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the editor disposes the list of the copy history its side sheet
	/// shows.
	/// </summary>
	[Test]
	public void Dispose_Disposes_The_Shown_Copy_History_List()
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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		CopyHistoryViewModel copyHistoryList = sut.CopyHistoryList!;

		// Act
		sut.Dispose();

		// Assert
		copyHistoryList.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the editor releases the signals that highlight a row, scroll to it
	/// and show it, so no view can subscribe to them any more.
	/// </summary>
	[Test]
	public void Dispose_Releases_The_Signals_Of_The_Tree()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.Dispose();

		// Assert
		System.Action subscribeToHighlight = () => sut.HighlightSignal.Subscribe(static _ => { });

		System.Action subscribeToScroll = () => sut.ScrollSignal.Subscribe(static _ => { });

		System.Action subscribeToShow = () => sut.ShowSignal.Subscribe(static _ => { });

		subscribeToHighlight
			.Should()
			.Throw<ObjectDisposedException>();

		subscribeToScroll
			.Should()
			.Throw<ObjectDisposedException>();

		subscribeToShow
			.Should()
			.Throw<ObjectDisposedException>();
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditFileCommand" />: the tab of an encrypted file opens on the UI thread when its contents
	/// are shown there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task EditFileCommand_Opens_The_Tab_On_The_UI_Thread()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		List<bool> openedOnUiThread = [];

		TaskCompletionSource<bool> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IProtectionScenarios protectionScenarios = Substitute.For<IProtectionScenarios>();

			// The password dialog answers on the UI thread once the test closes it.
			protectionScenarios
				.ShowFileContentsAsync(file)
				.Returns(answer.Task);

			builder.RegisterInstance(protectionScenarios);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.EditingFiles.Items.CollectionChanged += (_, _) => openedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task editing = sut
			.EditFileCommand
			.ExecuteAsync(file);

		answer.SetResult(true);

		await editing;

		// Assert
		openedOnUiThread
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditNoteAsync" />: the note of a protected object is declared sensitive to the dialog.
	/// </summary>
	[Test]
	public async Task EditNoteAsync_Declares_The_Note_Of_A_Protected_Object_Sensitive([Values] EncryptionStatus encryptionStatus)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: encryptionStatus);

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult());

			builder.RegisterInstance(textInputPrompt);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.EditNoteAsync(file);

		// Assert
		await textInputPrompt.Received(1).RequestMultilineTextAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			encryptionStatus != EncryptionStatus.None);
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditNoteAsync" />: the note of the dialog is stored through the note editor.
	/// </summary>
	[Test]
	public async Task EditNoteAsync_Delegates_To_Note_Editor()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		string storedNote = RandomString.Create(20);

		string editedNote = RandomString.Create(20);

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		INoteEditor noteEditor = Substitute.For<INoteEditor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult(true, editedNote));

			INoteReader noteReader = Substitute.For<INoteReader>();

			noteReader
				.ReadNote(file)
				.Returns(storedNote);

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(noteEditor);

			builder.RegisterInstance(noteReader);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.EditNoteAsync(file);

		// Assert
		await textInputPrompt.Received(1).RequestMultilineTextAsync(
			storedNote,
			file.Name,
			Arg.Any<bool>());

		await noteEditor.Received(1).EditAsync(
			file,
			editedNote);
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditNoteAsync" />: a cancelled dialog leaves the note untouched.
	/// </summary>
	[Test]
	public async Task EditNoteAsync_Keeps_Note_When_Dialog_Is_Cancelled()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		INoteEditor noteEditor = Substitute.For<INoteEditor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult());

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(noteEditor);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.EditNoteAsync(file);

		// Assert
		await noteEditor.DidNotReceive().EditAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditNoteAsync" />: the note goes to the note editor on the UI thread when the dialog answers
	/// there after the edit has started.
	/// </summary>
	[AvaloniaTest]
	public async Task EditNoteAsync_Stores_The_Note_On_The_UI_Thread()
	{
		// Arrange
		List<bool> storedOnUiThread = [];

		TaskCompletionSource<TextInputResult> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			INoteEditor noteEditor = Substitute.For<INoteEditor>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(answer.Task);

			noteEditor
				.When(x => x.EditAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<string>()))
				.Do(_ => storedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(noteEditor);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		Task editing = sut.EditNoteAsync(ItemDtoFactory.CreateFileDto());

		answer.SetResult(new TextInputResult(true, RandomString.Create(20)));

		await editing;

		// Assert
		storedOnUiThread
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditNoteCommand" /> CanExecute.
	/// </summary>
	[Test]
	public void EditNoteCommand_CanExecute_Is_Denied_In_Read_Only_Mode_And_For_An_Encrypted_Object([Values] bool isReadOnly, [Values] EncryptionStatus encryptionStatus)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		bool canExecute = sut
			.EditNoteCommand
			.CanExecute(ItemDtoFactory.CreateFileDto(encryptionStatus: encryptionStatus));

		// Assert
		canExecute
			.Should()
			.Be(!isReadOnly && encryptionStatus != EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// <see cref="EditorViewModel.EditNoteCommand" /> CanExecute.
	/// </summary>
	[Test]
	public void EditNoteCommand_CanExecute_Returns_False_Without_An_Object()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		bool canExecute = sut
			.EditNoteCommand
			.CanExecute(null);

		// Assert
		canExecute
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.EncryptFolderAsync" />: open files are closed and the folder is encrypted.
	/// </summary>
	[Test]
	public async Task EncryptFolderAsync_Closes_Open_Files_And_Encrypts_The_Folder()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true)];

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.AddRange(editingFiles.Concat(executingFiles));

		IFolderProtection folderProtection = Substitute.For<IFolderProtection>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(folderProtection);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.EncryptFolderAsync(folder);

		// Assert
		editingFiles
			.Should()
			.OnlyContain(x => !x.IsEditing);

		executingFiles
			.Should()
			.OnlyContain(x => !x.IsExecuting);

		await folderProtection
			.Received(1)
			.EncryptFolderAsync(Arg.Any<FolderDto>(), Arg.Any<FileDto[]>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.EncryptFolderAsync" />: a folder without files is not encrypted.
	/// </summary>
	[Test]
	public async Task EncryptFolderAsync_Does_Nothing_If_Missing_Files()
	{
		// Arrange
		IFolderProtection folderProtection = Substitute.For<IFolderProtection>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(folderProtection);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.EncryptFolderAsync(ItemDtoFactory.CreateFolderDto());

		// Assert
		await folderProtection
			.DidNotReceiveWithAnyArgs()
			.EncryptFolderAsync(default!, default!);
	}

	/// <summary>
	/// <see cref="EditorViewModel.EncryptFolderCommand" /> CanExecute: only a folder that belongs to no keeper, itself
	/// included, and holds no protected contents is encrypted, and not in read-only mode.
	/// </summary>
	[Test]
	[TestCase(false, false, EncryptionStatus.None, false, ExpectedResult = true)]
	[TestCase(true, false, EncryptionStatus.None, false, ExpectedResult = false)]
	[TestCase(false, true, EncryptionStatus.None, false, ExpectedResult = false)]
	[TestCase(false, false, EncryptionStatus.Encrypted, false, ExpectedResult = false)]
	[TestCase(false, false, EncryptionStatus.Decrypted, false, ExpectedResult = false)]
	[TestCase(false, false, EncryptionStatus.None, true, ExpectedResult = false)]
	public bool EncryptFolderCommand_CanExecute_Allows_Only_A_Folder_Without_Protection(
		bool isInsideKeeper,
		bool isKeeper,
		EncryptionStatus childStatus,
		bool isReadOnly)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FileDto child = ItemDtoFactory.CreateFileDto(encryptionStatus: childStatus);

		child.Parent = folder;

		folder
			.Children
			.Add(child);

		if (isKeeper)
		{
			folder.EncryptedDek = RandomValues.CreateBytes(10);
		}

		if (isInsideKeeper)
		{
			FolderDto keeper = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

			keeper.EncryptedDek = RandomValues.CreateBytes(10);

			folder.Parent = keeper;
		}

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		return sut
			.EncryptFolderCommand
			.CanExecute(folder);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: contents are not loaded when the file is already executing.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Does_Not_Load_Contents_Of_An_Already_Executing_File()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IExecutionEngine engine = Substitute.For<IExecutionEngine>();

			engine
				.IsExecuting(Arg.Any<Guid>())
				.Returns(true);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(ItemDtoFactory.CreateFileDto());

		// Assert
		await dbAccess
			.DidNotReceive()
			.GetFileContentsAsync(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: a protected file whose contents stay hidden, as the password was not given,
	/// is neither read nor run.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Does_Not_Run_A_Locked_File_Left_Closed()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		IProtectionScenarios protectionScenarios = Substitute.For<IProtectionScenarios>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The password is not given.
			protectionScenarios
				.ShowFileContentsAsync(dto)
				.Returns(false);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(protectionScenarios);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(dto);

		// Assert
		await protectionScenarios
			.Received(1)
			.ShowFileContentsAsync(dto);

		await dbAccess
			.DidNotReceive()
			.GetFileContentsAsync(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: contents that fail their check are not run.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Does_Not_Run_Damaged_Contents()
	{
		// Arrange
		IExecutionEngine engine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = RandomValues.CreateBytes(10),
				IsValid = false
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(ItemDtoFactory.CreateFileDto());

		// Assert
		await engine
			.DidNotReceive()
			.ExecuteAsync(Arg.Any<ExecuteFileParameters>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: contents the session key does not open are not run.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Does_Not_Run_When_The_Decryption_Fails()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateFolderDto();

		keeper.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto dto = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		keeper
			.Children
			.Add(dto);

		dto.Parent = keeper;

		IExecutionEngine engine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = RandomValues.CreateBytes(10),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			sessionKeyStore
				.Decrypt(Arg.Any<Guid>(), Arg.Any<ContentIdentity>(), Arg.Any<byte[]>())
				.Throws(new AuthenticationTagMismatchException());

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder.RegisterInstance(sessionKeyStore);

			// The real cipher, so the contents reach the session key whichever call opens them.
			builder
				.RegisterType<ContentCipher>()
				.As<IContentCipher>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(dto);

		// Assert
		await engine
			.DidNotReceive()
			.ExecuteAsync(Arg.Any<ExecuteFileParameters>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: a read the database could not answer is not run.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Does_Not_Run_When_The_Read_Fails()
	{
		// Arrange
		IExecutionEngine engine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.ThrowsAsync(new InvalidOperationException());

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(ItemDtoFactory.CreateFileDto());

		// Assert
		await engine
			.DidNotReceive()
			.ExecuteAsync(Arg.Any<ExecuteFileParameters>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: a read the database could not answer goes to the reporter of database
	/// failures, as in the editors.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Hands_A_Failed_Read_To_The_Failure_Reporter()
	{
		// Arrange
		InvalidOperationException failure = new();

		IDbFailureReporter failureReporter = Substitute.For<IDbFailureReporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.ThrowsAsync(failure);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(failureReporter);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(ItemDtoFactory.CreateFileDto());

		// Assert
		failureReporter
			.Received(1)
			.Report(failure, Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: the file is marked executing, added to executing files, and executed by the engine.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Marks_The_File_Executing_And_Runs_It()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		IExecutionEngine engine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			engine
				.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
				.Returns(true);

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(dto);

		// Assert
		dto.IsExecuting
			.Should()
			.BeTrue();

		sut.ExecutingFiles
			.Should()
			.Contain(dto);

		await engine
			.Received(1)
			.ExecuteAsync(Arg.Any<ExecuteFileParameters>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: a protected file runs with its contents opened by the session key of its
	/// keeper, and the run keeps the keeper for the changes.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Runs_A_Decrypted_File_With_Its_Opened_Contents()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateFolderDto();

		keeper.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto dto = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		keeper
			.Children
			.Add(dto);

		dto.Parent = keeper;

		byte[] opened = RandomValues.CreateBytes(10);

		ExecuteFileParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			byte[] stored = RandomValues.CreateBytes(16);

			ValidatedContents contents = new()
			{
				Contents = stored,
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(dto.Id)
				.Returns(contents);

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			sessionKeyStore
				.Decrypt(keeper.Id, ContentIdentity.Contents, stored)
				.Returns(opened);

			IExecutionEngine engine = Substitute.For<IExecutionEngine>();

			engine
				.ExecuteAsync(Arg.Do<ExecuteFileParameters>(x => parameters = x))
				.Returns(true);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(engine);

			builder.RegisterInstance(sessionKeyStore);

			// The real cipher, so the contents reach the session key whichever call opens them.
			builder
				.RegisterType<ContentCipher>()
				.As<IContentCipher>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(dto);

		// Assert
		parameters!.Contents
			.Should()
			.Equal(opened);

		parameters.KeeperId
			.Should()
			.Be(keeper.Id);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: a file that is not protected runs with its stored contents and without a
	/// key, even under a keeper.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Runs_A_File_That_Is_Not_Protected_Without_A_Key()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto.Parent = ItemDtoFactory.CreateKeeperDto(isUnlocked: true);

		byte[] stored = RandomValues.CreateBytes(10);

		ExecuteFileParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = stored,
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(dto.Id)
				.Returns(contents);

			IExecutionEngine engine = Substitute.For<IExecutionEngine>();

			engine
				.ExecuteAsync(Arg.Do<ExecuteFileParameters>(x => parameters = x))
				.Returns(true);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(dto);

		// Assert
		parameters!.Contents
			.Should()
			.Equal(stored);

		parameters.KeeperId
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: a file that may run a program or a script runs only once the user agrees.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Runs_An_Executable_Only_When_Confirmed([Values] bool isConfirmed)
	{
		// Arrange
		IExecutionEngine engine = Substitute.For<IExecutionEngine>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(isConfirmed);

			engine
				.ExecuteAsync(Arg.Any<ExecuteFileParameters>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ExecuteFileAsync(ItemDtoFactory.CreateNamedFileDto("setup.exe"));

		// Assert
		await engine
			.Received(isConfirmed ? 1 : 0)
			.ExecuteAsync(Arg.Any<ExecuteFileParameters>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExecuteFileAsync" />: the file runs in the read-only mode of the editor, which keeps its changes
	/// out of the database.
	/// </summary>
	[Test]
	public async Task ExecuteFileAsync_Runs_The_File_In_The_Read_Only_Mode([Values] bool isReadOnly)
	{
		// Arrange
		ExecuteFileParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IExecutionEngine engine = Substitute.For<IExecutionEngine>();

			engine
				.ExecuteAsync(Arg.Do<ExecuteFileParameters>(x => parameters = x))
				.Returns(true);

			builder.RegisterInstance(engine);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IFileExecutor>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<FileExecutionScenario>()
				.As<IFileExecutionScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		await sut.ExecuteFileAsync(ItemDtoFactory.CreateFileDto());

		// Assert
		parameters!.IsReadOnly
			.Should()
			.Be(isReadOnly);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExpandCollapseAllFoldersAsync" />: all folders are expanded or collapsed, and the selection is kept on expand and reset on collapse.
	/// </summary>
	[Test]
	public async Task ExpandCollapseAllFoldersAsync_Applies_To_All_Folders_And_Resets_Selection_On_Collapse([Values] bool isExpandAll)
	{
		// Arrange
		FolderDto selectedFolder = ItemDtoFactory.CreateFolderDto();

		FolderDto[] folders = [.. ItemDtoFactory.CreateFolderDtos(5)];

		folders = [.. folders, .. selectedFolder.ToEnumerable()];

		foreach (FolderDto folder in folders)
		{
			foreach (FolderDto child in ItemDtoFactory.CreateFolderDtos(5))
			{
				child.Parent = folder;

				folder
					.Children
					.Add(child);
			}
		}

		WorkSession session = new();

		folders
			.GetFolders()
			.ForEach(x => session.SetExpanded(x.Id, !isExpandAll));

		session.SetSelected(selectedFolder.Id, true);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterInstance(session)
			.AsImplementedInterfaces());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange(folders);

		sut.SelectedNode = sut
			.ShownNodes
			.Single(x => x.Model == selectedFolder);

		// Act
		await sut.ExpandCollapseAllFoldersAsync(isExpandAll);

		// Assert
		folders.GetFolders().Select(x => session.IsExpanded(x.Id))
			.Should()
			.OnlyContain(x => x == isExpandAll);

		if (isExpandAll)
		{
			sut.SelectedNode
				.Should()
				.NotBeNull();

			session.IsSelected(selectedFolder.Id)
				.Should()
				.BeTrue();
		}
		else
		{
			sut.SelectedNode
				.Should()
				.BeNull();

			session.IsSelected(selectedFolder.Id)
				.Should()
				.BeFalse();
		}
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExpandCollapseAllFoldersAsync" />: the search is cleared, so all folders are those it
	/// hid too.
	/// </summary>
	[Test]
	public async Task ExpandCollapseAllFoldersAsync_Clears_The_Search()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.Search.Text = "needle";

		time.Advance(PastThePause);

		// Act
		await sut.ExpandCollapseAllFoldersAsync(isExpanded: true);

		// Assert
		sut.Search.Query
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ExportCommand" />: the checked objects with the folders on the way are exported when an
	/// object is checked, else every object.
	/// </summary>
	[Test]
	public async Task ExportCommand_Exports_The_Checked_Objects_If_Any([Values] bool hasChecked)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		HashSet<Guid> ids = hasChecked ? [file.Id] : [];

		IDataExporter dataExporter = Substitute.For<IDataExporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session
				.Hierarchy
				.Add(file);

			ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

			checkMarks
				.GetCheckedWithParents(session.Hierarchy)
				.Returns(ids);

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance(dataExporter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.ExportCommand
			.ExecuteAsync(null);

		// Assert
		await dataExporter
			.Received(hasChecked ? 1 : 0)
			.ExportPartAsync(sut.Hierarchy, ids);

		await dataExporter
			.Received(hasChecked ? 0 : 1)
			.ExportDataAsync(sut.Hierarchy);
	}

	/// <summary>
	/// <see cref="EditorViewModel.HideAllFileContentsAsync" />: all open files are closed and their contents re-encrypted.
	/// </summary>
	[Test]
	public async Task HideAllFileContentsAsync_Closes_Open_Files_And_Hides_All_Contents()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true,
			encryptionStatus: EncryptionStatus.Decrypted)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true,
			encryptionStatus: EncryptionStatus.Decrypted)];

		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange(editingFiles.Concat(executingFiles));

		// Act
		await sut.HideAllFileContentsAsync();

		// Assert
		editingFiles
			.Should()
			.OnlyContain(x => !x.IsEditing);

		executingFiles
			.Should()
			.OnlyContain(x => !x.IsExecuting);

		// Marking the objects and dropping the keys belongs to the encryption service.
		contentVisibility
			.Received(1)
			.HideAllContents(Arg.Any<IEnumerable<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.HideAllFileContentsAsync" />: a file open with contents that are not protected stays open, and
	/// nobody is asked to close it.
	/// </summary>
	[Test]
	public async Task HideAllFileContentsAsync_Leaves_An_Open_Plain_File_Open()
	{
		// Arrange
		FileDto plain = ItemDtoFactory.CreateFileDto(isEditing: true);

		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(plain);

		// Act
		await sut.HideAllFileContentsAsync();

		// Assert
		plain.IsEditing
			.Should()
			.BeTrue();

		await confirmationPrompt
			.DidNotReceive()
			.RequestYesCancelAsync(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.HideAllFileContentsAsync" />: hidden contents refresh the command that hides everything.
	/// </summary>
	[Test]
	public async Task HideAllFileContentsAsync_Refreshes_The_Hide_All_Command()
	{
		// Arrange
		bool isRefreshed = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IProtectionScenarios protectionScenarios = Substitute.For<IProtectionScenarios>();

			protectionScenarios
				.HideAllContentsAsync()
				.Returns(true);

			builder.RegisterInstance(protectionScenarios);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.HideAllFileContentsCommand.CanExecuteChanged += (_, _) => isRefreshed = true;

		// Act
		await sut.HideAllFileContentsAsync();

		// Assert
		isRefreshed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.HideAllFileContentsAsync" />: hidden contents leave the auto-lock nothing to wait for.
	/// </summary>
	[Test]
	public async Task HideAllFileContentsAsync_Tells_The_Auto_Lock()
	{
		// Arrange
		IAutoLockControl autoLockControl = Substitute.For<IAutoLockControl>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(autoLockControl);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.HideAllFileContentsAsync();

		// Assert
		autoLockControl
			.Received(1)
			.RefreshAutoLock();
	}

	/// <summary>
	/// <see cref="EditorViewModel.HideFileContentsAsync" />: the file is closed and its contents marked encrypted.
	/// </summary>
	[Test]
	public async Task HideFileContentsAsync_Closes_The_File_And_Hides_Its_Contents([Values] bool isEditing)
	{
		// Arrange
		FileDto file = isEditing
			? ItemDtoFactory.CreateFileDto(isEditing: true)
			: ItemDtoFactory.CreateFileDto(isExecuting: true);

		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.HideFileContentsAsync(file);

		// Assert
		// Marking the object and dropping the key belongs to the encryption service.
		contentVisibility
			.Received(1)
			.HideFileContents(file);

		file.IsEditing
			.Should()
			.BeFalse();

		file.IsExecuting
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.HideFolderContentsAsync" />: the folder's open files are closed and its contents hidden.
	/// </summary>
	[Test]
	public async Task HideFolderContentsAsync_Closes_Open_Files_And_Hides_The_Contents()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true)];

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.AddRange(editingFiles.Concat(executingFiles));

		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.HideFolderContentsAsync(folder);

		// Assert
		editingFiles
			.Should()
			.OnlyContain(x => !x.IsEditing);

		executingFiles
			.Should()
			.OnlyContain(x => !x.IsExecuting);

		contentVisibility
			.Received(1)
			.HideFolderContents(Arg.Any<FolderDto>());
	}

	/// <summary>
	/// <see cref="ViewModelBase.Hierarchy" />: a tree left without objects ends the multiple selection and the check of
	/// every shown object.
	/// </summary>
	[Test]
	public void Hierarchy_Left_Empty_Ends_The_Multiple_Selection()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsCheckAll = true,
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFileDto());

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut
			.Hierarchy
			.Clear();

		// Assert
		bool[] states = [sut.IsMultipleSelection, sut.IsCheckAll];

		states
			.Should()
			.OnlyContain(static x => !x);
	}

	/// <summary>
	/// <see cref="ViewModelBase.Hierarchy" />: a change of the number of objects refreshes the commands of the multiple
	/// selection.
	/// </summary>
	[Test]
	public void Hierarchy_Refreshes_The_Multiple_Selection_Commands()
	{
		// Arrange
		List<string> refreshed = [];

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.SetCheckAllCommand.CanExecuteChanged += (_, _) => refreshed.Add(nameof(sut.SetCheckAllCommand));

		sut.SetMultipleSelectionCommand.CanExecuteChanged += (_, _) => refreshed.Add(nameof(sut.SetMultipleSelectionCommand));

		// Act
		sut
			.Hierarchy
			.Add(ItemDtoFactory.CreateFileDto());

		// Assert
		refreshed
			.Should()
			.BeEquivalentTo(nameof(sut.SetCheckAllCommand), nameof(sut.SetMultipleSelectionCommand));
	}

	/// <summary>
	/// <see cref="EditorViewModel.HierarchySummary" />: a new editor counts the objects of the tree of the work session.
	/// </summary>
	[Test]
	public void HierarchySummary_Counts_The_Objects_Of_The_Session_Tree()
	{
		// Arrange
		ExplorerItemDtoBase[] hierarchy = [.. ItemDtoFactory.CreateFolderDtos(5).Concat<ExplorerItemDtoBase>(ItemDtoFactory.CreateFileDtos(5))];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session
				.Hierarchy
				.AddRange(hierarchy);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		// Act
		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Assert
		sut.HierarchySummary
			.Should()
			.Be(hierarchy.GetCount().AsString());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: the results of the content search go with the objects that an import
	/// replaces, and stay when it adds to them.
	/// </summary>
	[Test]
	public async Task ImportAsync_Clears_The_Content_Search_Only_On_Replacement([Values] bool isReplacement)
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IImportScenario import = Substitute.For<IImportScenario>();

			import
				.ImportAsync(Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					ItemDtoFactory.CreateLoadedHierarchy([]),
					isReplacement ? ImportMode.Replace : ImportMode.Append));

			builder.RegisterInstance(import);

			// The search of the tree waits for a pause in typing.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		ContentSearchResultsViewModel results = sut
			.ContentSearch
			.Results;

		results.Begin(TextQueryFactory.CreateTextQuery());

		results.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Act
		await sut.ImportAsync();

		// Assert
		results.Rows
			.Should()
			.HaveCount(isReplacement ? 0 : 2);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: an import that replaces leaves only the imported objects in the tree.
	/// </summary>
	[Test]
	public async Task ImportAsync_Clears_The_Hierarchy_On_Replacement()
	{
		// Arrange
		FolderDto imported = ItemDtoFactory.CreateFolderDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					ItemDtoFactory.CreateLoadedHierarchy([imported]),
					ImportMode.Replace));

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(ItemDtoFactory.CreateFolderDto());

		// Act
		await sut.ImportAsync();

		// Assert
		sut.Hierarchy
			.Should()
			.Equal(imported);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: the search is cleared once objects are imported, and kept when the import
	/// ends without them.
	/// </summary>
	[Test]
	public async Task ImportAsync_Clears_The_Search_Once_Imported([Values] bool isImported)
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IImportScenario import = Substitute.For<IImportScenario>();

			import
				.ImportAsync(Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(isImported
					? new ImportDataResult(
						ItemDtoFactory.CreateLoadedHierarchy([]),
						ImportMode.Append)
					: null);

			builder.RegisterInstance(import);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.Search.Text = "needle";

		time.Advance(PastThePause);

		// Act
		await sut.ImportAsync();

		// Assert
		sut.Search.Query
			.Should()
			.Be(isImported ? null : TextQueryFactory.CreateTextQuery("needle"));
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: the open files are closed before the import starts.
	/// </summary>
	[Test]
	public async Task ImportAsync_Closes_The_Open_Files_First()
	{
		// Arrange
		FileDto opened = ItemDtoFactory.CreateFileDto(isEditing: true);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(opened);

		// Act
		await sut.ImportAsync();

		// Assert
		opened.IsEditing
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: an import that replaces the tree closes the right side sheet, and one that
	/// appends leaves it open.
	/// </summary>
	[Test]
	public async Task ImportAsync_Closes_The_Right_Side_Sheet_Only_On_Replacement([Values] bool isReplacement)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					LoadedHierarchy.Empty,
					isReplacement ? ImportMode.Replace : ImportMode.Append));

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsRightSideSheetOpened = true;

		// Act
		await sut.ImportAsync();

		// Assert
		sut.IsRightSideSheetOpened
			.Should()
			.Be(!isReplacement);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: an import counts the objects of the tree again.
	/// </summary>
	[Test]
	public async Task ImportAsync_Counts_The_Objects_Again()
	{
		// Arrange
		FileDto imported = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					ItemDtoFactory.CreateLoadedHierarchy([imported]),
					ImportMode.Append));

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ImportAsync();

		// Assert
		sut.HierarchySummary
			.Should()
			.Be(new ExplorerItemDtoBase[] { imported }.GetCount().AsString());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: an import that replaces forgets the expanded and selected objects of the tree
	/// replaced, also for an object read back with the same identifier.
	/// </summary>
	[Test]
	public async Task ImportAsync_Forgets_The_Tree_State_On_Replacement()
	{
		// Arrange
		FolderDto replaced = ItemDtoFactory.CreateFolderDto();

		FolderDto imported = ItemDtoFactory.CreateFolderDto(id: replaced.Id);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			WorkSession session = new();

			session.SetExpanded(replaced.Id, true);

			session.SetSelected(replaced.Id, true);

			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					ItemDtoFactory.CreateLoadedHierarchy([imported]),
					ImportMode.Replace));

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(replaced);

		// Act
		await sut.ImportAsync();

		// Assert
		ExplorerNodeViewModelBase row = sut
			.ShownNodes
			.Single();

		row.Model
			.Should()
			.BeSameAs(imported);

		bool[] states = [row.IsExpanded, row.IsSelected];

		states
			.Should()
			.OnlyContain(static x => !x);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: a refusal to close the open files leaves the import unstarted.
	/// </summary>
	[Test]
	public async Task ImportAsync_Imports_Nothing_When_The_Open_Files_Stay_Open()
	{
		// Arrange
		FileDto opened = ItemDtoFactory.CreateFileDto(isEditing: true);

		IDataImporter dataImporter = Substitute.For<IDataImporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			// The user keeps the files open.
			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(false);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(opened);

		// Act
		await sut.ImportAsync();

		// Assert
		opened.IsEditing
			.Should()
			.BeTrue();

		await dataImporter
			.DidNotReceive()
			.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: an import that appends puts the imported objects after those in the tree.
	/// </summary>
	[Test]
	public async Task ImportAsync_Keeps_The_Hierarchy_On_Appending()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FolderDto imported = ItemDtoFactory.CreateFolderDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					ItemDtoFactory.CreateLoadedHierarchy([imported]),
					ImportMode.Append));

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		// Act
		await sut.ImportAsync();

		// Assert
		sut.Hierarchy
			.Should()
			.Equal(folder, imported);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: a failed import leaves the tree as it is.
	/// </summary>
	[Test]
	public async Task ImportAsync_Keeps_The_Hierarchy_When_The_Import_Fails()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			// The import fails.
			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns((ImportDataResult?)null);

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		// Act
		await sut.ImportAsync();

		// Assert
		sut.Hierarchy
			.Should()
			.Equal(folder);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: the current hierarchy is passed to the data exchange service for import.
	/// </summary>
	[Test]
	public async Task ImportAsync_Passes_The_Hierarchy_To_The_Data_Exchange()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true)];

		IDataImporter dataImporter = Substitute.For<IDataImporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(dataImporter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange(editingFiles);

		sut
			.Hierarchy
			.AddRange(executingFiles);

		// Act
		await sut.ImportAsync();

		// Assert
		await dataImporter
			.Received(1)
			.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: an import that replaces the tree refreshes the command that hides everything,
	/// as the replaced objects may have been shown.
	/// </summary>
	[Test]
	public async Task ImportAsync_Refreshes_The_Hide_All_Command_On_Replacement()
	{
		// Arrange
		bool isRefreshed = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IImportScenario import = Substitute.For<IImportScenario>();

			import
				.ImportAsync(Arg.Any<Collection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					LoadedHierarchy.Empty,
					ImportMode.Replace));

			builder.RegisterInstance(import);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.HideAllFileContentsCommand.CanExecuteChanged += (_, _) => isRefreshed = true;

		// Act
		await sut.ImportAsync();

		// Assert
		isRefreshed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ImportAsync" />: the rows of the imported objects show them expanded and selected as they were
	/// stored, and that is not saved once more.
	/// </summary>
	[Test]
	public async Task ImportAsync_Shows_The_Imported_Objects_As_They_Were_Stored()
	{
		// Arrange
		FolderDto expanded = ItemDtoFactory.CreateFolderDto();

		FileDto selected = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDataImporter dataImporter = Substitute.For<IDataImporter>();

			dataImporter
				.ImportDataAsync(Arg.Any<IReadOnlyCollection<ExplorerItemDtoBase>>())
				.Returns(new ImportDataResult(
					ItemDtoFactory.CreateLoadedHierarchy(
						[expanded, selected],
						expandedIds: [expanded.Id],
						selectedIds: [selected.Id]),
					ImportMode.Append));

			builder.RegisterInstance(dataImporter);

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<ImportScenario>()
				.As<IImportScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, so that a change of the selection would be saved.
		sut.IsWindowShown = true;

		// Act
		await sut.ImportAsync();

		// Assert
		bool[] states =
		[
			sut.ShownNodes[0].IsExpanded,
			sut.ShownNodes[1].IsSelected,
			sut.ShownNodes[0].IsSelected,
			sut.ShownNodes[1].IsExpanded
		];

		states
			.Should()
			.Equal(true, true, false, false);

		await propertyWriter.DidNotReceive().UpdateIsExpandedAsync(
			Arg.Any<Guid>(),
			Arg.Any<bool>());

		await propertyWriter.DidNotReceive().UpdateIsSelectedAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.Initialize" />: the navigation column and the read-only mode come from the supplied settings.
	/// </summary>
	[AvaloniaTest]
	public void Initialize_Initializes_Properties()
	{
		// Arrange
		int positiveValue = RandomValues.CreateInt(100, 300);

		EditorWindowSettings windowSettings = new()
		{
			IsReadOnly = true,
			IsTopmost = true,
			NavigationColumnWidth = positiveValue - 20,
			Size = new(positiveValue, positiveValue),
			WindowState = WindowShowState.Normal,
			X = positiveValue,
			Y = positiveValue
		};

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.Initialize(windowSettings, windowWidth: positiveValue);

		// Assert
		sut.NavigationColumnWidth
			.Should()
			.Be(windowSettings.NavigationColumnWidth);

		sut.IsReadOnly
			.Should()
			.Be(windowSettings.IsReadOnly);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Initialize" />: a stored width that cannot size a view gives the navigation column a third
	/// of the window, while the read-only mode still comes from the settings.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0.0)]
	[TestCase(-10.0)]
	[TestCase(double.PositiveInfinity)]
	public void Initialize_Without_A_Usable_Stored_Width_Gives_The_Navigation_Column_A_Third_Of_The_Window(double storedWidth)
	{
		// Arrange
		EditorWindowSettings windowSettings = new()
		{
			IsReadOnly = true,
			NavigationColumnWidth = storedWidth
		};

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.Initialize(windowSettings, windowWidth: 900.0);

		// Assert
		sut.NavigationColumnWidth
			.Should()
			.Be(300.0);

		sut.IsReadOnly
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Initialize" />: without stored settings the navigation column takes a third of the
	/// window.
	/// </summary>
	[AvaloniaTest]
	public void Initialize_Without_Settings_Gives_The_Navigation_Column_A_Third_Of_The_Window()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.Initialize(null, windowWidth: 900.0);

		// Assert
		sut.NavigationColumnWidth
			.Should()
			.Be(300.0);
	}

	/// <summary>
	/// <see cref="EditorViewModel.IsActionInProgress" />: a change refreshes, once each, the commands that stay off while
	/// an action runs, and no other.
	/// </summary>
	[Test]
	public void IsActionInProgress_Refreshes_The_Commands_That_Stay_Off_During_An_Action()
	{
		// Arrange
		List<string> refreshed = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The commands are refreshed through the dispatcher.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		foreach (PropertyInfo property in typeof(EditorViewModel)
			.GetProperties()
			.Where(static x => x.PropertyType.IsAssignableTo(typeof(IRelayCommand))))
		{
			((IRelayCommand)property.GetValue(sut)!).CanExecuteChanged += (_, _) => refreshed.Add(property.Name);
		}

		// Act
		sut.IsActionInProgress = true;

		// Assert
		refreshed
			.Should()
			.BeEquivalentTo(
				nameof(sut.AddCommand),
				nameof(sut.ChangePasswordCommand),
				nameof(sut.CopyContentByContextMenuCommand),
				nameof(sut.DecryptFolderCommand),
				nameof(sut.DeleteCommand),
				nameof(sut.EditFileCommand),
				nameof(sut.EditNoteCommand),
				nameof(sut.EncryptFolderCommand),
				nameof(sut.ExecuteFileCommand),
				nameof(sut.ExportCommand),
				nameof(sut.ImportCommand),
				nameof(sut.RenameCommand),
				nameof(sut.SeedBrokenSamplesCommand),
				nameof(sut.SeedLargeSamplesCommand),
				nameof(sut.SeedSamplesCommand),
				nameof(sut.SetCheckAllCommand),
				nameof(sut.SetFavoriteCommand),
				nameof(sut.SetMultipleSelectionCommand),
				nameof(sut.ShowFavoritesCommand),
				nameof(sut.ShowFileContentsCommand),
				nameof(sut.ShowFolderContentsCommand),
				nameof(sut.ShowHotkeysEditorCommand));
	}

	/// <summary>
	/// <see cref="EditorViewModel.IsReadOnly" />: a change of the mode refreshes the commands that add and delete objects.
	/// </summary>
	[Test]
	public void IsReadOnly_Refreshes_The_Add_And_Delete_Commands()
	{
		// Arrange
		List<string> refreshed = [];

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.AddCommand.CanExecuteChanged += (_, _) => refreshed.Add(nameof(sut.AddCommand));

		sut.DeleteCommand.CanExecuteChanged += (_, _) => refreshed.Add(nameof(sut.DeleteCommand));

		// Act
		sut.IsReadOnly = true;

		// Assert
		refreshed
			.Should()
			.BeEquivalentTo(nameof(sut.AddCommand), nameof(sut.DeleteCommand));
	}

	/// <summary>
	/// <see cref="EditorViewModel.IsReadOnly" />: a change of the mode reaches the embedded editors.
	/// </summary>
	[Test]
	public void IsReadOnly_Tells_The_Embedded_Editors()
	{
		// Arrange
		IMessenger messenger = new StrongReferenceMessenger();

		EditorReadOnlyModeChangedMessage? sent = null;

		messenger.Register<EditorReadOnlyModeChangedMessage>(this, (_, message) => sent = message);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(messenger);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.IsReadOnly = true;

		// Assert
		sent
			.Should()
			.Be(new EditorReadOnlyModeChangedMessage(true));
	}

	/// <summary>
	/// <see cref="EditorViewModel.IsRightSideSheetOpened" />: closing the right side sheet disposes the list of the copy
	/// history it showed.
	/// </summary>
	[Test]
	public void IsRightSideSheetOpened_Disposes_The_Copy_History_List_When_The_Sheet_Closes()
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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		CopyHistoryViewModel copyHistoryList = sut.CopyHistoryList!;

		// Act
		sut.IsRightSideSheetOpened = false;

		// Assert
		copyHistoryList.IsDisposed
			.Should()
			.BeTrue();

		sut.CopyHistoryList
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.NavigationColumnWidth" />: the width is clamped to less than the view width when the view shrinks.
	/// </summary>
	[Test]
	public void NavigationColumnWidth_Is_Clamped_To_Less_Than_The_View_Width()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		const double initialViewWidth = 1000.0;

		sut.ViewWidth = initialViewWidth;

		sut.NavigationColumnWidth = initialViewWidth / 2;

		// Act
		sut.ViewWidth = initialViewWidth / 4;

		// Assert
		sut.NavigationColumnWidth
			.Should()
			.BeLessThan(sut.ViewWidth);
	}

	/// <summary>
	/// <see cref="EditorViewModel.NotifyDecryptedContentsChanged" />: decrypted contents keep the countdown running.
	/// </summary>
	[Test]
	public void NotifyDecryptedContentsChanged_Arms_The_Countdown_For_Decrypted_Contents()
	{
		// Arrange
		IAutoLockService autoLock = Substitute.For<IAutoLockService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(autoLock);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted)]);

		// Act
		sut.NotifyDecryptedContentsChanged();

		// Assert
		autoLock
			.Received(1)
			.Arm();

		autoLock
			.DidNotReceive()
			.Stop();
	}

	/// <summary>
	/// <see cref="EditorViewModel.NotifyDecryptedContentsChanged" />: nothing left decrypted stops the countdown.
	/// </summary>
	[Test]
	public void NotifyDecryptedContentsChanged_Stops_The_Countdown_Without_Decrypted_Contents()
	{
		// Arrange
		IAutoLockService autoLock = Substitute.For<IAutoLockService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(autoLock);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted)]);

		// Act
		sut.NotifyDecryptedContentsChanged();

		// Assert
		autoLock
			.Received(1)
			.Stop();

		autoLock
			.DidNotReceive()
			.Arm();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(CheckMarksChangedMessage)" />: a change of the checks refreshes the delete command.
	/// </summary>
	[Test]
	public void Receive_CheckMarksChanged_Refreshes_The_Delete_Command()
	{
		// Arrange
		int refreshCount = 0;

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.DeleteCommand.CanExecuteChanged += (_, _) => refreshCount++;

		// Act
		sut.Receive(new CheckMarksChangedMessage(new HashSet<Guid> { Guid.NewGuid() }));

		// Assert
		refreshCount
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(CheckMarksChangedMessage)" />: the rows of the objects whose check changed, nested
	/// ones too, show the new check, and the other rows stay as they are.
	/// </summary>
	[Test]
	public void Receive_CheckMarksChanged_Refreshes_The_Rows_Of_The_Changed_Objects()
	{
		// Arrange
		FileDto changed = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [changed, ItemDtoFactory.CreateFileDto()]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session
				.Hierarchy
				.Add(folder);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		List<Guid> refreshed = [];

		using IDisposable subscription = sut
			.ShownNodes
			.Flatten(static x => x.Children)
			.Select(static x => x.WhenPropertyChanged(y => y.IsChecked, notifyOnInitialValue: false))
			.Merge()
			.Subscribe(x => refreshed.Add(x.Sender.Model.Id));

		// Act
		sut.Receive(new CheckMarksChangedMessage(new HashSet<Guid> { folder.Id, changed.Id }));

		// Assert
		refreshed
			.Should()
			.BeEquivalentTo([folder.Id, changed.Id]);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(CloseEditingFileMessage)" />: a file the editor is asked to close loses its tab,
	/// which does not hand the focus on.
	/// </summary>
	[Test]
	public void Receive_CloseEditingFile_Closes_The_Tab()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.EditingFiles
			.OpenInEditor(file);

		// Act
		sut.Receive(new CloseEditingFileMessage(file));

		// Assert
		sut.EditingFiles.Items
			.Should()
			.BeEmpty();

		file.IsEditing
			.Should()
			.BeFalse();

		sut.EditingFiles.HandsFocusOn
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ConfirmUpdateMessage)" />: the question goes to the dialog, and its answer is
	/// the reply.
	/// </summary>
	[Test]
	public async Task Receive_ConfirmUpdate_Replies_With_The_Answer_Of_The_Dialog()
	{
		// Arrange
		const string text = "Version 0.2.0 is available.";

		IMessenger messenger = new StrongReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(text, Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(messenger);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		_ = mock.Create<EditorViewModel>();

		// Act
		bool answer = await messenger.Send(new ConfirmUpdateMessage(text));

		// Assert
		answer
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(OpenAtTargetMessage)" />: the file opens in a tab.
	/// </summary>
	[Test]
	public void Receive_OpenAtTarget_Opens_The_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.Receive(new OpenAtTargetMessage(file));

		// Assert
		sut.EditingFiles.Items
			.Should()
			.Equal(file);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(SessionAutoLockedMessage)" />: the expiry closes the open files and hides every content.
	/// </summary>
	[Test]
	public async Task Receive_SessionAutoLocked_Closes_Files_And_Hides_Contents()
	{
		// Arrange
		FileDto editingFile = ItemDtoFactory.CreateFileDto(
			isEditing: true,
			encryptionStatus: EncryptionStatus.Decrypted);

		FileDto executingFile = ItemDtoFactory.CreateFileDto(
			isExecuting: true,
			encryptionStatus: EncryptionStatus.Decrypted);

		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		IMessenger messenger = new WeakReferenceMessenger();

		List<Task> scheduled = [];

		WorkSession session = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			exceptionHandler
				.When(static x => x.Watch(Arg.Any<Task>()))
				.Do(callInfo => scheduled.Add(callInfo.Arg<Task>()));

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([editingFile, executingFile]);

		session.EditorTabs = new()
		{
			Files = [editingFile],
			PreviousFile = null,
			SelectedFile = editingFile
		};

		// Act
		messenger.Send(new SessionAutoLockedMessage());

		await Task.WhenAll([.. scheduled]);

		// Assert
		editingFile.IsEditing
			.Should()
			.BeFalse();

		executingFile.IsExecuting
			.Should()
			.BeFalse();

		session.EditorTabs.Files
			.Should()
			.BeEmpty();

		contentVisibility
			.Received(1)
			.HideAllContents(Arg.Any<IEnumerable<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(SessionAutoLockedMessage)" />: an editor that cannot persist its changes
	/// does not keep the contents decrypted.
	/// </summary>
	[Test]
	public async Task Receive_SessionAutoLocked_Hides_Contents_When_An_Editor_Cannot_Save()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(
			isEditing: true,
			encryptionStatus: EncryptionStatus.Decrypted);

		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		IMessenger messenger = new StrongReferenceMessenger();

		object recipient = new();

		messenger.Register<FlushEditorsMessage>(recipient, static (_, message) => message.Reply(false));

		List<Task> scheduled = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			exceptionHandler
				.When(static x => x.Watch(Arg.Any<Task>()))
				.Do(callInfo => scheduled.Add(callInfo.Arg<Task>()));

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([file]);

		// Act
		messenger.Send(new SessionAutoLockedMessage());

		await Task.WhenAll([.. scheduled]);

		// Assert
		file.IsEditing
			.Should()
			.BeFalse();

		contentVisibility
			.Received(1)
			.HideAllContents(Arg.Any<IEnumerable<ExplorerItemDtoBase>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(SessionAutoLockedMessage)" />: a plain file stays open in its tab.
	/// </summary>
	[Test]
	public async Task Receive_SessionAutoLocked_Leaves_A_Plain_File_Open()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IMessenger messenger = new WeakReferenceMessenger();

		List<Task> scheduled = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			exceptionHandler
				.When(static x => x.Watch(Arg.Any<Task>()))
				.Do(callInfo => scheduled.Add(callInfo.Arg<Task>()));

			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([file]);

		sut
			.EditingFiles
			.OpenInEditor(file);

		// Act
		messenger.Send(new SessionAutoLockedMessage());

		await Task.WhenAll([.. scheduled]);

		// Assert
		file.IsEditing
			.Should()
			.BeTrue();

		sut.EditingFiles.Items
			.Should()
			.Equal(file);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(SessionAutoLockedMessage)" />: once the contents are hidden, the command that hides
	/// them all is asked again whether it can run.
	/// </summary>
	[Test]
	public async Task Receive_SessionAutoLocked_Refreshes_The_Hide_All_Command()
	{
		// Arrange
		bool isRefreshed = false;

		IMessenger messenger = new WeakReferenceMessenger();

		List<Task> scheduled = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			exceptionHandler
				.When(static x => x.Watch(Arg.Any<Task>()))
				.Do(callInfo => scheduled.Add(callInfo.Arg<Task>()));

			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.HideAllFileContentsCommand.CanExecuteChanged += (_, _) => isRefreshed = true;

		// Act
		messenger.Send(new SessionAutoLockedMessage());

		await Task.WhenAll([.. scheduled]);

		// Assert
		isRefreshed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(SessionAutoLockedMessage)" />: the countdown is stopped once, after the contents are
	/// hidden.
	/// </summary>
	[Test]
	public async Task Receive_SessionAutoLocked_Stops_The_Countdown()
	{
		// Arrange
		IAutoLockService autoLock = Substitute.For<IAutoLockService>();

		IMessenger messenger = new WeakReferenceMessenger();

		List<Task> scheduled = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			exceptionHandler
				.When(static x => x.Watch(Arg.Any<Task>()))
				.Do(callInfo => scheduled.Add(callInfo.Arg<Task>()));

			builder.RegisterInstance(autoLock);

			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<ContentVisibility>()
				.As<IContentVisibility>();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.AddRange([ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted)]);

		// Act
		messenger.Send(new SessionAutoLockedMessage());

		await Task.WhenAll([.. scheduled]);

		// Assert
		autoLock
			.Received(1)
			.Stop();

		autoLock
			.DidNotReceive()
			.Arm();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ShowContentSearchMessage)" />: the window comes forward and shows the content
	/// search with the text, but only comes forward while a dialog is open in it.
	/// </summary>
	[TestCase(false, "text")]
	[TestCase(true, null)]
	public void Receive_ShowContentSearch_Leaves_An_Open_Dialog_Alone(bool isDialogOpen, string? expected)
	{
		// Arrange
		IMainWindowActivator mainWindowActivator = Substitute.For<IMainWindowActivator>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogCloser dialogCloser = Substitute.For<IDialogCloser>();

			// A substitute would return a dialog of its own.
			dialogCloser
				.FindShownDialog(DialogHostIdentifiers.Main)
				.Returns(isDialogOpen ? Substitute.For<IShownDialog>() : null);

			builder.RegisterInstance(dialogCloser);

			builder.RegisterInstance(mainWindowActivator);

			builder
				.RegisterType<ScopeViewFactory>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.Receive(new ShowContentSearchMessage(new SelectedText("text", ObjectId: null)));

		// Assert
		mainWindowActivator
			.Received(1)
			.ActivateMainWindow();

		sut.ContentSearch.IsOpen
			.Should()
			.Be(!isDialogOpen);

		sut.ContentSearch.Text
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Receive(ShowInEditorMessage)" />: the folders that hold the object are expanded.
	/// </summary>
	[Test]
	public void Receive_ShowInEditor_Expands_The_Folders_Of_The_Object()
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

		WorkSession session = new();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterInstance(session)
			.AsImplementedInterfaces());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(outer);

		// Act
		sut.Receive(new ShowInEditorMessage(file.Id));

		// Assert
		FolderDto[] folders = [outer, inner];

		folders.Select(x => session.IsExpanded(x.Id))
			.Should()
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="EditorViewModel.RenameCommand" />: the dialog is headed by the rename of the object.
	/// </summary>
	[Test]
	public async Task RenameCommand_Heads_The_Dialog_With_The_Name_Of_The_Object()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textInputPrompt);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.RenameCommand
			.ExecuteAsync(file);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.Header != null && x.Header.EndsWith(QuoteBuilder.Build(file.Name))));
	}

	/// <summary>
	/// <see cref="EditorViewModel.RenameCommand" />: the object is renamed on the UI thread when the dialog answers there
	/// after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task RenameCommand_Renames_The_Object_On_The_UI_Thread()
	{
		// Arrange
		List<bool> renamedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			hierarchyEditor
				.When(x => x.RenameAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<string>()))
				.Do(_ => renamedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(hierarchyEditor);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		Task renaming = sut
			.RenameCommand
			.ExecuteAsync(ItemDtoFactory.CreateFileDto());

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10)
		});

		await renaming;

		// Assert
		renamedOnUiThread
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ResetSelectedObject" />: SelectedNode is cleared and the row's IsSelected is reset.
	/// </summary>
	[Test]
	public void ResetSelectedObject_Resets_IsSelected_Property_And_SelectedNode()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		WorkSession session = new();

		session.SetSelected(dto.Id, true);

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterInstance(session)
			.AsImplementedInterfaces());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(dto);

		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		// Act
		sut.ResetSelectedObject();

		// Assert
		sut.SelectedNode
			.Should()
			.BeNull();

		session.IsSelected(dto.Id)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ResetSelectedObject" />: the object that was selected is saved as not selected.
	/// </summary>
	[Test]
	public void ResetSelectedObject_Saves_The_Object_As_Not_Selected()
	{
		// Arrange
		List<SavedSelection> saved = [];

		FileDto selected = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

			WorkSession session = new();

			session.SetSelected(selected.Id, true);

			propertyWriter
				.When(x => x.UpdateIsSelectedAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<bool>()))
				.Do(call => saved.Add(new(call.ArgAt<ExplorerItemDtoBase>(0).Id, call.ArgAt<bool>(1))));

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.Add(selected);

		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		// Only what the reset saves counts.
		saved.Clear();

		// Act
		sut.ResetSelectedObject();

		// Assert
		saved
			.Should()
			.Equal(new SavedSelection(selected.Id, false));
	}

	/// <summary>
	/// <see cref="EditorViewModel.ResetSelectedObjectCommand" />: the command runs only while a row of the tree is selected.
	/// </summary>
	[Test]
	public void ResetSelectedObjectCommand_Needs_A_Selected_Row()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(ItemDtoFactory.CreateFileDto());

		bool canRunUnselected = sut
			.ResetSelectedObjectCommand
			.CanExecute(null);

		// Act
		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		// Assert
		canRunUnselected
			.Should()
			.BeFalse();

		sut.ResetSelectedObjectCommand.CanExecute(null)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.RestartApplication" />: the application is asked to start again once it stops.
	/// </summary>
	[Test]
	public void RestartApplication_Asks_For_A_Restart()
	{
		// Arrange
		List<RestartAppMessage> sent = [];

		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<RestartAppMessage>(this, (_, message) => sent.Add(message));

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(messenger);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.RestartApplication();

		// Assert
		sent
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="EditorViewModel.RestartAutoLockCommand" />: the countdown starts over from the delay in the settings.
	/// </summary>
	[Test]
	public void RestartAutoLockCommand_Starts_The_Countdown_Over()
	{
		// Arrange
		IAutoLockService autoLock = Substitute.For<IAutoLockService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(autoLock);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut
			.RestartAutoLockCommand
			.Execute(null);

		// Assert
		autoLock
			.Received(1)
			.Arm();
	}

	/// <summary>
	/// <see cref="EditorViewModel.RestoreSelection" />: the row of the object the work session keeps selected is selected
	/// again without being saved once more.
	/// </summary>
	[Test]
	public async Task RestoreSelection_Selects_The_Row_Of_The_Object_Kept_Selected()
	{
		// Arrange
		FileDto selected = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session.SetSelected(selected.Id, true);

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, so that a change of the selection would be saved.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.AddRange([ItemDtoFactory.CreateFileDto(), selected]);

		// Act
		sut.RestoreSelection();

		// Assert
		sut.SelectedNode!.Model
			.Should()
			.BeSameAs(selected);

		await propertyWriter.DidNotReceive().UpdateIsSelectedAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.Search" />: a search that shows the selected object asks the tree to bring its row into
	/// view.
	/// </summary>
	[Test]
	public void Search_Brings_The_Selected_Row_Into_View()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		FolderDto folder = ItemDtoFactory.CreateNamedFolderDto("folder");

		FileDto file = ItemDtoFactory.CreateNamedFileDto("needle");

		file.Parent = folder;

		folder
			.Children
			.Add(file);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		ExplorerNodeViewModelBase folderRow = sut
			.ShownNodes
			.Single();

		ExplorerNodeViewModelBase fileRow = folderRow
			.Children
			.Single();

		sut.SelectedNode = fileRow;

		List<IReadOnlyList<ExplorerNodeViewModelBase>> scrolls = [];

		using IDisposable subscription = sut
			.ScrollSignal
			.Subscribe(scrolls.Add);

		sut.Search.Text = "needle";

		// Act
		time.Advance(PastThePause);

		// Assert
		scrolls
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Equal(folderRow, fileRow);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Search" />: a search that hides the selected object leaves it.
	/// </summary>
	[Test]
	public void Search_Leaves_A_Selected_Object_It_Hides()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(ItemDtoFactory.CreateNamedFileDto("other"));

		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		sut.Search.Text = "needle";

		// Act
		time.Advance(PastThePause);

		// Assert
		sut.SelectedNode
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.Search" />: the search of a new window, as after the return from the favorites, leaves the
	/// checks of the work session as they are.
	/// </summary>
	[Test]
	public void Search_Of_A_New_Window_Keeps_The_Checks()
	{
		// Arrange
		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFileDto());

			builder.RegisterInstance(checkMarks);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		// Act
		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Assert
		checkMarks
			.DidNotReceive()
			.UncheckAll(sut.Hierarchy);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Search" />: a search opens the folders on the way to the objects it matches.
	/// </summary>
	[Test]
	public void Search_Opens_The_Folders_On_The_Way_To_The_Matches()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		FolderDto outer = ItemDtoFactory.CreateNamedFolderDto("outer");

		FolderDto inner = ItemDtoFactory.CreateNamedFolderDto("inner");

		FileDto file = ItemDtoFactory.CreateNamedFileDto("needle");

		file.Parent = inner;

		inner.Parent = outer;

		inner
			.Children
			.Add(file);

		outer
			.Children
			.Add(inner);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(outer);

		ExplorerNodeViewModelBase outerRow = sut
			.ShownNodes
			.Single();

		ExplorerNodeViewModelBase innerRow = outerRow
			.Children
			.Single();

		sut.Search.Text = "needle";

		// Act
		time.Advance(PastThePause);

		// Assert
		bool[] states = [outerRow.IsExpanded, innerRow.IsExpanded];

		states
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.Search" />: a new search unchecks every object in the multiple selection mode and leaves
	/// the checks alone outside it.
	/// </summary>
	[Test]
	public void Search_Unchecks_Every_Object_In_The_Multiple_Selection([Values] bool isMultipleSelection)
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = isMultipleSelection
			};

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.Search.Text = "needle";

		// Act
		time.Advance(PastThePause);

		// Assert
		checkMarks
			.Received(isMultipleSelection ? 1 : 0)
			.UncheckAll(sut.Hierarchy);
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectedNode" />: the row left is cleared and its object saved as not selected, also when
	/// the tree never showed the row and so did not clear it.
	/// </summary>
	[Test]
	public void SelectedNode_Clears_The_Row_Left_That_The_Tree_Did_Not()
	{
		// Arrange
		List<SavedSelection> saved = [];

		FileDto left = ItemDtoFactory.CreateFileDto();

		FileDto chosen = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

			WorkSession session = new();

			session.SetSelected(left.Id, true);

			propertyWriter
				.When(x => x.UpdateIsSelectedAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<bool>()))
				.Do(call => saved.Add(new(call.ArgAt<ExplorerItemDtoBase>(0).Id, call.ArgAt<bool>(1))));

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.AddRange([left, chosen]);

		ExplorerNodeViewModelBase leftRow = sut.ShownNodes[0];

		ExplorerNodeViewModelBase chosenRow = sut.ShownNodes[1];

		sut.SelectedNode = leftRow;

		// Act
		// The tree marks the row chosen, while the row left was never shown.
		chosenRow.IsSelected = true;

		sut.SelectedNode = chosenRow;

		// Assert
		leftRow.IsSelected
			.Should()
			.BeFalse();

		saved
			.Should()
			.Equal(new SavedSelection(chosen.Id, true), new SavedSelection(left.Id, false));
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectedNode" />: in read-only mode a selection in the tree is not saved.
	/// </summary>
	[Test]
	public async Task SelectedNode_In_Read_Only_Mode_Saves_No_Selection()
	{
		// Arrange
		FileDto chosen = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.Add(chosen);

		sut.IsReadOnly = true;

		ExplorerNodeViewModelBase row = sut
			.ShownNodes
			.Single();

		// Act
		row.IsSelected = true;

		sut.SelectedNode = row;

		// Assert
		await propertyWriter.DidNotReceive().UpdateIsSelectedAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectedNode" />: the selection of an object removed from the tree is not saved, as the
	/// object is no longer in the database.
	/// </summary>
	[Test]
	public async Task SelectedNode_Saves_Nothing_For_An_Object_Removed_From_The_Tree()
	{
		// Arrange
		FileDto removed = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session.SetSelected(removed.Id, true);

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.Add(removed);

		sut.SelectedNode = sut
			.ShownNodes
			.Single();

		sut
			.Hierarchy
			.Remove(removed);

		// Act
		// The tree drops the selection of an object it no longer holds.
		sut.SelectedNode = null;

		// Assert
		await propertyWriter.DidNotReceive().UpdateIsSelectedAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectedNode" />: a selection moved in the tree saves the object left and the object
	/// chosen, each in its new state.
	/// </summary>
	[Test]
	public void SelectedNode_Saves_The_Object_Left_And_The_Object_Chosen()
	{
		// Arrange
		List<SavedSelection> saved = [];

		FileDto left = ItemDtoFactory.CreateFileDto();

		FileDto chosen = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

			WorkSession session = new();

			session.SetSelected(left.Id, true);

			propertyWriter
				.When(x => x.UpdateIsSelectedAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<bool>()))
				.Do(call => saved.Add(new(call.ArgAt<ExplorerItemDtoBase>(0).Id, call.ArgAt<bool>(1))));

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.AddRange([left, chosen]);

		ExplorerNodeViewModelBase leftRow = sut.ShownNodes[0];

		ExplorerNodeViewModelBase chosenRow = sut.ShownNodes[1];

		sut.SelectedNode = leftRow;

		// Only what the move of the selection saves counts.
		saved.Clear();

		// Act
		// The tree clears the row left and marks the row chosen before it reports the new selection.
		leftRow.IsSelected = false;

		chosenRow.IsSelected = true;

		sut.SelectedNode = chosenRow;

		// Assert
		saved
			.Should()
			.Equal(new SavedSelection(left.Id, false), new SavedSelection(chosen.Id, true));
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectedNode" />: while an action runs, a selection in the tree is not saved.
	/// </summary>
	[Test]
	public async Task SelectedNode_While_An_Action_Runs_Saves_No_Selection()
	{
		// Arrange
		FileDto chosen = ItemDtoFactory.CreateFileDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.Add(chosen);

		sut.Receive(new ShowProgressBarMessage(true));

		ExplorerNodeViewModelBase row = sut
			.ShownNodes
			.Single();

		// Act
		row.IsSelected = true;

		sut.SelectedNode = row;

		// Assert
		await propertyWriter.DidNotReceive().UpdateIsSelectedAsync(
			Arg.Any<ExplorerItemDtoBase>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectObjectCommand" />: the row selected before is saved as not selected, so one object
	/// at most stays selected in the database.
	/// </summary>
	[Test]
	public void SelectObjectCommand_Saves_The_Object_Left_As_Not_Selected()
	{
		// Arrange
		List<SavedSelection> saved = [];

		FileDto left = ItemDtoFactory.CreateFileDto();

		FileDto chosen = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

			WorkSession session = new();

			session.SetSelected(left.Id, true);

			propertyWriter
				.When(x => x.UpdateIsSelectedAsync(
					Arg.Any<ExplorerItemDtoBase>(),
					Arg.Any<bool>()))
				.Do(call => saved.Add(new(call.ArgAt<ExplorerItemDtoBase>(0).Id, call.ArgAt<bool>(1))));

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The window of the editor is shown, as in the application.
		sut.IsWindowShown = true;

		sut
			.Hierarchy
			.AddRange([left, chosen]);

		sut.SelectedNode = sut.ShownNodes[0];

		// Act
		sut
			.SelectObjectCommand
			.Execute(sut.ShownNodes[1]);

		// Assert
		saved
			.Should()
			.Equal(new SavedSelection(chosen.Id, true), new SavedSelection(left.Id, false));
	}

	/// <summary>
	/// <see cref="EditorViewModel.SelectObjectCommand" />: the row is marked selected and becomes the SelectedNode.
	/// </summary>
	[Test]
	public void SelectObjectCommand_Selects_The_Row()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		WorkSession session = new();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterInstance(session)
			.AsImplementedInterfaces());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(dto);

		ExplorerNodeViewModelBase row = sut
			.ShownNodes
			.Single();

		// Act
		sut
			.SelectObjectCommand
			.Execute(row);

		// Assert
		session.IsSelected(dto.Id)
			.Should()
			.BeTrue();

		sut.SelectedNode
			.Should()
			.BeSameAs(row);
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetCheckAllCommand" />: the check of every object goes by what the search shows.
	/// </summary>
	[Test]
	public void SetCheckAllCommand_Checks_What_The_Search_Shows()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateNamedFileDto("needle"));

			builder.RegisterInstance(checkMarks);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.Search.Text = "needle";

		time.Advance(PastThePause);

		// Act
		sut
			.SetCheckAllCommand
			.Execute(true);

		// Assert
		checkMarks
			.Received(1)
			.CheckShown(sut.Hierarchy, sut.Search.Filter);

		sut.IsCheckAll
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetCheckAllCommand" />: the check of every object is offered only in the multiple
	/// selection mode.
	/// </summary>
	[Test]
	public void SetCheckAllCommand_Needs_The_Multiple_Selection([Values] bool isMultipleSelection)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsMultipleSelection = isMultipleSelection
			};

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFileDto());

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		bool canExecute = sut
			.SetCheckAllCommand
			.CanExecute(true);

		// Assert
		canExecute
			.Should()
			.Be(isMultipleSelection);
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetCheckAllCommand" />: turned off, it unchecks every object.
	/// </summary>
	[Test]
	public void SetCheckAllCommand_Unchecks_Every_Object_When_Turned_Off()
	{
		// Arrange
		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsCheckAll = true,
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFileDto());

			builder.RegisterInstance(checkMarks);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut
			.SetCheckAllCommand
			.Execute(false);

		// Assert
		checkMarks
			.Received(1)
			.UncheckAll(sut.Hierarchy);

		sut.IsCheckAll
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetFavoriteAsync" />: the IsFavorite flag is toggled and the change is delegated to the property writer.
	/// </summary>
	[Test]
	public async Task SetFavoriteAsync_Toggles_And_Delegates_To_Property_Writer([Values] bool initialValue)
	{
		// Arrange
		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto.IsFavorite = initialValue;

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>(TypedParameter.From(propertyWriter));

		// Act
		await sut.SetFavoriteAsync(dto);

		// Assert
		dto.IsFavorite
			.Should()
			.NotBe(initialValue);

		await propertyWriter
			.Received(1)
			.UpdateIsFavoriteAsync(dto);
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetMultipleSelectionCommand" />: the mode is offered only for a tree with objects and while
	/// no action runs.
	/// </summary>
	[Test]
	public void SetMultipleSelectionCommand_Needs_Objects_And_No_Running_Action([Values] bool hasObjects, [Values] bool isActionInProgress)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			if (hasObjects)
			{
				session
					.Hierarchy
					.Add(ItemDtoFactory.CreateFileDto());
			}

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.IsActionInProgress = isActionInProgress;

		// Act
		bool canExecute = sut
			.SetMultipleSelectionCommand
			.CanExecute(true);

		// Assert
		canExecute
			.Should()
			.Be(hasObjects && !isActionInProgress);
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetMultipleSelectionCommand" />: a change of the mode refreshes the delete command, as
	/// the command then deletes another set of objects.
	/// </summary>
	[Test]
	public void SetMultipleSelectionCommand_Refreshes_The_Delete_Command()
	{
		// Arrange
		int refreshCount = 0;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFileDto());

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut.DeleteCommand.CanExecuteChanged += (_, _) => refreshCount++;

		// Act
		sut
			.SetMultipleSelectionCommand
			.Execute(true);

		// Assert
		refreshCount
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="EditorViewModel.SetMultipleSelectionCommand" />: turned off, the mode unchecks every object and ends the
	/// check of every shown object.
	/// </summary>
	[Test]
	public void SetMultipleSelectionCommand_Unchecks_Every_Object_When_Turned_Off()
	{
		// Arrange
		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				IsCheckAll = true,
				IsMultipleSelection = true
			};

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFileDto());

			builder.RegisterInstance(checkMarks);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut
			.SetMultipleSelectionCommand
			.Execute(false);

		// Assert
		checkMarks
			.Received(1)
			.UncheckAll(sut.Hierarchy);

		bool[] states = [sut.IsMultipleSelection, sut.IsCheckAll];

		states
			.Should()
			.OnlyContain(static x => !x);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFavorites" />: the switch to the favorites closes the editors of the open tabs.
	/// </summary>
	[AvaloniaTest]
	public void ShowFavorites_Closes_The_Editors()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(file);

		sut
			.EditingFiles
			.OpenInEditor(file);

		// Act
		sut.ShowFavorites();

		// Assert
		sut.EditingFiles.Items
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFavorites" />: the switch to the favorites disposes the list of the shown copy
	/// history.
	/// </summary>
	[AvaloniaTest]
	public void ShowFavorites_Disposes_The_Shown_Copy_History_List()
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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.ShowCopyHistoryCommand
			.Execute(null);

		CopyHistoryViewModel copyHistoryList = sut.CopyHistoryList!;

		// Act
		sut.ShowFavorites();

		// Assert
		copyHistoryList.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFavorites" />: the work session keeps the tabs of the editor with the selected one
	/// and the previous one.
	/// </summary>
	[AvaloniaTest]
	public void ShowFavorites_Keeps_The_Editor_Tabs_In_The_Session()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3)];

		WorkSession session = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		EditingFilesViewModel editingFiles = sut.EditingFiles;

		sut
			.Hierarchy
			.AddRange(files);

		files.ForEach(editingFiles.OpenInEditor);

		editingFiles.SelectedIndex = 1;

		editingFiles.PreviousFile = files[2];

		// Act
		sut.ShowFavorites();

		// Assert
		EditorTabsState? kept = session.EditorTabs;

		kept!.Files
			.Should()
			.Equal(files);

		kept.SelectedFile
			.Should()
			.BeSameAs(files[1]);

		kept.PreviousFile
			.Should()
			.BeSameAs(files[2]);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFavorites" />: the window gives way to the favorites window.
	/// </summary>
	[Test]
	public void ShowFavorites_Switches_To_The_Favorites()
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

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut.ShowFavorites();

		// Assert
		mainWindowLauncher
			.Received(1)
			.SwitchToFavorites();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFileContentsCommand" />: the auto-lock hears of the shown contents, and only when they
	/// show.
	/// </summary>
	[Test]
	public async Task ShowFileContentsCommand_Tells_The_Auto_Lock_Only_When_The_Contents_Show([Values] bool isShown)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		IAutoLockControl autoLockControl = Substitute.For<IAutoLockControl>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

			contentVisibility
				.ShowFileContentsAsync(file)
				.Returns(isShown);

			builder.RegisterInstance(autoLockControl);

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.ShowFileContentsCommand
			.ExecuteAsync(file);

		// Assert
		autoLockControl
			.Received(isShown ? 1 : 0)
			.RefreshAutoLock();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFolderContentsAsync" />: open files are closed and the folder's contents are shown.
	/// </summary>
	[Test]
	public async Task ShowFolderContentsAsync_Closes_Open_Files_And_Shows_The_Contents()
	{
		// Arrange
		FileDto[] editingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isEditing: true)];

		FileDto[] executingFiles = [.. ItemDtoFactory.CreateFileDtos(
			count: 5,
			isExecuting: true)];

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.AddRange(editingFiles.Concat(executingFiles));

		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesCancelAsync(Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<ExecutingFiles>()
				.As<IExecutingFiles>()
				.SingleInstance();

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WeakReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ShowFolderContentsAsync(folder);

		// Assert
		editingFiles
			.Should()
			.OnlyContain(x => !x.IsEditing);

		executingFiles
			.Should()
			.OnlyContain(x => !x.IsExecuting);

		await contentVisibility
			.Received(1)
			.ShowFolderContentsAsync(Arg.Any<FolderDto>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowFolderContentsAsync" />: a folder without files shows nothing.
	/// </summary>
	[Test]
	public async Task ShowFolderContentsAsync_Does_Nothing_If_Missing_Files()
	{
		// Arrange
		IContentVisibility contentVisibility = Substitute.For<IContentVisibility>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(contentVisibility);

			builder
				.RegisterType<OpenFilesCloser>()
				.As<IOpenFilesCloser>();

			builder
				.RegisterType<ProtectionScenarios>()
				.As<IProtectionScenarios>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut.ShowFolderContentsAsync(ItemDtoFactory.CreateFolderDto());

		// Assert
		await contentVisibility
			.DidNotReceiveWithAnyArgs()
			.ShowFolderContentsAsync(default!);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowHotkeysEditorCommand" />: the hotkey tracking pauses while the hotkey editor is open and
	/// starts again after it.
	/// </summary>
	[Test]
	public async Task ShowHotkeysEditorCommand_Pauses_The_Hotkey_Tracking_While_The_Editor_Is_Open()
	{
		// Arrange
		IHotkeysPrompt hotkeysPrompt = Substitute.For<IHotkeysPrompt>();

		IKeyboardInputHook hook = Substitute.For<IKeyboardInputHook>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsStore settingsStore = Substitute.For<IAppSettingsStore>();

			// The hook is a lazy singleton that an earlier window has already used.
			Lazy<IKeyboardInputHook> lazyHook = new(() => hook);

			_ = lazyHook.Value;

			hotkeysPrompt
				.EditHotkeysAsync(Arg.Any<string>(), Arg.Any<IEnumerable<KeyStroke>>())
				.Returns(new EditingHotkeysResult(IsSaved: false, NewHotkeys: []));

			hook
				.IsRunning
				.Returns(true);

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings(trackHotkeys: true));

			builder.RegisterInstance(hotkeysPrompt);

			builder.RegisterInstance(lazyHook);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<HotkeysEditingScenario>()
				.As<IHotkeysEditingScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.ShowHotkeysEditorCommand
			.ExecuteAsync(ItemDtoFactory.CreateFileDto());

		// Assert
		Received.InOrder(() =>
		{
			_ = hook.StopTrackingAsync();

			_ = hotkeysPrompt.EditHotkeysAsync(Arg.Any<string>(), Arg.Any<IEnumerable<KeyStroke>>());

			_ = hook.StartTrackingAsync();
		});
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowHotkeysEditorCommand" />: the hotkey editor starts from the hotkeys of the file, and
	/// only the hotkeys it saves are written.
	/// </summary>
	[Test]
	public async Task ShowHotkeysEditorCommand_Writes_The_Saved_Hotkeys([Values] bool isSaved)
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(2));

		KeyStroke[] current = [.. dto.Hotkeys.ToKeyStrokes()];

		KeyStroke[] newHotkeys = [.. HotkeyFactory.CreateHotkeyDtos(1).ToKeyStrokes()];

		IHotkeysPrompt hotkeysPrompt = Substitute.For<IHotkeysPrompt>();

		IFileHotkeyEditor fileHotkeyEditor = Substitute.For<IFileHotkeyEditor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			hotkeysPrompt
				.EditHotkeysAsync(Arg.Any<string>(), Arg.Any<IEnumerable<KeyStroke>>())
				.Returns(new EditingHotkeysResult(isSaved, newHotkeys));

			builder.RegisterInstance(hotkeysPrompt);

			builder.RegisterInstance(fileHotkeyEditor);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<HotkeysEditingScenario>()
				.As<IHotkeysEditingScenario>();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.ShowHotkeysEditorCommand
			.ExecuteAsync(dto);

		// Assert
		await hotkeysPrompt
			.Received(1)
			.EditHotkeysAsync(Arg.Any<string>(), Arg.Is<IEnumerable<KeyStroke>>(x => x.SequenceEqual(current)));

		await fileHotkeyEditor.Received(isSaved ? 1 : 0).OverwriteAsync(
			dto,
			newHotkeys,
			sut.Hierarchy);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: the row of an object that leaves the tree is disposed.
	/// </summary>
	[Test]
	public void ShownNodes_Dispose_The_Row_Of_An_Object_That_Leaves_The_Tree()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		ExplorerNodeViewModelBase row = sut
			.ShownNodes
			.Single();

		// Act
		sut
			.Hierarchy
			.Remove(folder);

		// Assert
		row.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: in read-only mode an expanded folder is not saved.
	/// </summary>
	[Test]
	public async Task ShownNodes_In_Read_Only_Mode_Saves_No_Expanded_Folder()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		sut.IsReadOnly = true;

		// Act
		sut.ShownNodes.Single().IsExpanded = true;

		// Assert
		await propertyWriter.DidNotReceive().UpdateIsExpandedAsync(
			folder.Id,
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: a folder added to the tree after it was shown is saved when it is expanded.
	/// </summary>
	[Test]
	public async Task ShownNodes_Saves_A_Folder_Added_Later_When_It_Is_Expanded()
	{
		// Arrange
		FolderDto parent = ItemDtoFactory.CreateFolderDto();

		FolderDto child = ItemDtoFactory.CreateFolderDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(parent);

		child.Parent = parent;

		parent
			.Children
			.Add(child);

		// Act
		sut.ShownNodes.FindNode(child)!.IsExpanded = true;

		// Assert
		await propertyWriter.Received(1).UpdateIsExpandedAsync(
			child.Id,
			true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: a folder of the tree is saved in the state it is turned to, expanded or
	/// collapsed.
	/// </summary>
	[Test]
	public async Task ShownNodes_Saves_A_Folder_Expanded_Or_Collapsed([Values] bool isExpanded)
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session.SetExpanded(folder.Id, !isExpanded);

			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		// Act
		sut.ShownNodes.Single().IsExpanded = isExpanded;

		// Assert
		await propertyWriter.Received(1).UpdateIsExpandedAsync(
			folder.Id,
			isExpanded);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: a folder inside another folder is saved when it is expanded.
	/// </summary>
	[Test]
	public async Task ShownNodes_Saves_A_Nested_Folder_When_It_Is_Expanded()
	{
		// Arrange
		FolderDto parent = ItemDtoFactory.CreateFolderDto();

		FolderDto child = ItemDtoFactory.CreateFolderDto();

		child.Parent = parent;

		parent
			.Children
			.Add(child);

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(parent);

		// Act
		sut.ShownNodes.FindNode(child)!.IsExpanded = true;

		// Assert
		await propertyWriter.Received(1).UpdateIsExpandedAsync(
			child.Id,
			true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: a folder that left the tree is not saved any more.
	/// </summary>
	[Test]
	public async Task ShownNodes_Saves_No_Folder_After_It_Left_The_Tree()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		ExplorerNodeViewModelBase row = sut
			.ShownNodes
			.Single();

		sut
			.Hierarchy
			.Remove(folder);

		// Act
		row.IsExpanded = true;

		// Assert
		await propertyWriter.DidNotReceive().UpdateIsExpandedAsync(
			folder.Id,
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: only the rows of the objects the search shows are shown.
	/// </summary>
	[Test]
	public void ShownNodes_Show_Only_The_Rows_The_Search_Shows()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		FileDto shown = ItemDtoFactory.CreateNamedFileDto("needle");

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(ItemDtoFactory.CreateNamedFileDto("other"));

		sut
			.Hierarchy
			.Add(shown);

		sut.Search.Text = "needle";

		// Act
		time.Advance(PastThePause);

		// Assert
		sut.ShownNodes.Select(static x => x.Model)
			.Should()
			.Equal(shown);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShownNodes" />: while an action runs, an expanded folder is not saved.
	/// </summary>
	[Test]
	public async Task ShownNodes_While_An_Action_Runs_Saves_No_Expanded_Folder()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IEntityPropertyWriter propertyWriter = Substitute.For<IEntityPropertyWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(propertyWriter);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(folder);

		sut.Receive(new ShowProgressBarMessage(true));

		// Act
		sut.ShownNodes.Single().IsExpanded = true;

		// Assert
		await propertyWriter.DidNotReceive().UpdateIsExpandedAsync(
			folder.Id,
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: the search is cleared, so it cannot hide the object.
	/// </summary>
	[Test]
	public void ShowObject_Clears_The_Search()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		FileDto file = ItemDtoFactory.CreateNamedFileDto("other");

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(file);

		sut.Search.Text = "needle";

		time.Advance(PastThePause);

		// Act
		sut.ShowObject(file.Id);

		// Assert
		sut.Search.Query
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowObject" />: the object is selected only once the window has loaded, as
	/// a selection made before would not be saved.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowObject_Selects_The_Object_Once_The_Window_Has_Loaded()
	{
		// Arrange
		List<bool> isLoadedAtSelection = [];

		FileDto shown = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditorViewModel sut = mock.Create<EditorViewModel>();

		sut
			.Hierarchy
			.Add(shown);

		EditorWindow window = new(sut);

		// The wait for the window to load follows a clock that stands still, so only the load can end it.
		Interaction
			.GetBehaviors(window.GetLogicalDescendants().OfType<TreeView>().Single())
			.OfType<ExplorerItemSignalsBehavior>()
			.Single()
			.TimeProvider = new FakeTimeProvider();

		using IDisposable selections = sut
			.WhenPropertyChanged(x => x.SelectedNode, notifyOnInitialValue: false)
			.Subscribe(_ => isLoadedAtSelection.Add(window.IsLoaded));

		// The window lays out its tree at once and loads only when the dispatcher gets to it.
		window.Show();

		// Act
		sut.ShowObject(shown.Id);

		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(
				() => sut.SelectedNode?.Model == shown,
				millisecondsDelay: 20,
				maxRepeats: 250);

		// Assert
		isLoadedAtSelection
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowPropertiesCommand" />: the properties dialog is headed by the name of the object.
	/// </summary>
	[Test]
	public async Task ShowPropertiesCommand_Heads_The_Dialog_With_The_Name_Of_The_Object()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IDialogService dialogService = Substitute.For<IDialogService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dialogService);

			// The command reads the local time zone of the clock, which the fake of the container has as null.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.ShowPropertiesCommand
			.ExecuteAsync(file);

		// Assert
		await dialogService
			.Received(1)
			.ShowPropertiesAsync(file.Name, Arg.Any<IEnumerable<PropertyDescription>>());
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowPropertiesCommand" />: the dates of the object are shown in the local time of the clock,
	/// in the regional format of the system.
	/// </summary>
	[Test]
	[SetCulture("en-GB")]
	public async Task ShowPropertiesCommand_Shows_The_Dates_In_Local_Time()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(createdAt: new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc));

		file.UpdatedAt = new DateTime(2026, 12, 10, 13, 0, 0, DateTimeKind.Utc);

		List<PropertyDescription> shown = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new();

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			IDialogService dialogService = Substitute.For<IDialogService>();

			dialogService
				.ShowPropertiesAsync(Arg.Any<string>(), Arg.Do<IEnumerable<PropertyDescription>>(shown.AddRange))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(dialogService);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		await sut
			.ShowPropertiesCommand
			.ExecuteAsync(file);

		// Assert
		shown
			.Should()
			.HaveCount(4);

		shown.Select(x => x.Value)
			.Should()
			.EndWith(["10/12/2026 21:00:00", "10/12/2026 22:00:00"]);
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowSettingsCommand" />: saved settings that turn the clipboard history on make it
	/// available in the window.
	/// </summary>
	[Test]
	public async Task ShowSettingsCommand_Enables_The_Clipboard_History_Turned_On()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The dialog is not shown here, so the session it would hold is edited by hand.
		ISettingsDraft draft = mock.Create<ISettingsDraft>();

		draft.Begin().TrackClipboardHistory = true;

		draft.Save();

		// Act
		await sut
			.ShowSettingsCommand
			.ExecuteAsync(null);

		// Assert
		sut.IsClipboardHistoryEnabled
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowSettingsCommand" />: settings closed without saving roll the previewed theme back
	/// and write nothing.
	/// </summary>
	[Test]
	public async Task ShowSettingsCommand_Rolls_The_Theme_Back_When_Not_Saved()
	{
		// Arrange
		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		IAppThemeService themeService = Substitute.For<IAppThemeService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(themeService);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The dialog is not shown here, so the session it would hold is started by hand.
		mock
			.Create<ISettingsDraft>()
			.Begin();

		// Act
		await sut
			.ShowSettingsCommand
			.ExecuteAsync(null);

		// Assert
		themeService
			.Received(1)
			.ApplyFromSettings();

		settingsStore
			.DidNotReceive()
			.Save();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ShowSettingsCommand" />: saved settings are written to the store.
	/// </summary>
	[Test]
	public async Task ShowSettingsCommand_Writes_The_Saved_Settings()
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings(trackHotkeys: true);

		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<BackgroundServices>()
				.AsImplementedInterfaces();

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// The dialog is not shown here, so the session it would hold is edited by hand.
		ISettingsDraft draft = mock.Create<ISettingsDraft>();

		draft.Begin().TrackHotkeys = true;

		draft.Save();

		// Act
		await sut
			.ShowSettingsCommand
			.ExecuteAsync(null);

		// Assert
		settingsStore
			.Received(1)
			.Overwrite(settings);

		settingsStore
			.Received(1)
			.Save();
	}

	/// <summary>
	/// <see cref="EditorViewModel.ToggleCheckCommand" />: the check of the object is toggled.
	/// </summary>
	[Test]
	public void ToggleCheckCommand_Toggles_The_Check_Of_The_Object()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		ICheckMarks checkMarks = Substitute.For<ICheckMarks>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(checkMarks);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		EditorViewModel sut = mock.Create<EditorViewModel>();

		// Act
		sut
			.ToggleCheckCommand
			.Execute(file);

		// Assert
		checkMarks
			.Received(1)
			.Toggle(file);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// A selection of an object the view model saves.
	/// </summary>
	/// <param name="Id">Identifier of the object.</param>
	/// <param name="IsSelected">Whether the object is saved as selected.</param>
	private sealed record SavedSelection(Guid Id, bool IsSelected);
	#endregion
}
