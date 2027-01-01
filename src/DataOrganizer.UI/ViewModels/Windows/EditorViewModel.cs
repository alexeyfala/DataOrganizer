using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.FilteredLists.Dto;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Messages;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Messages;
using DataOrganizer.Infrastructure.AppUpdates.Messages;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Helpers;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Messages;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Security.Messages;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Extensions;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.ViewModels.ContentSearch;
using DataOrganizer.UI.ViewModels.Hierarchy;
using DataOrganizer.Workflows.HierarchyExchange.Enums;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using DataOrganizer.Workflows.HierarchyScenarios.Interfaces;
using DataOrganizer.Workflows.SampleSeeding.Interfaces;
using DynamicData;
using DynamicData.Aggregation;
using DynamicData.Binding;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Windows;

/// <summary>
/// View model for <c>EditorWindow</c>.
/// </summary>
internal sealed partial class EditorViewModel :
	ViewModelBase,
	IRecipient<CheckMarksChangedMessage>,
	IRecipient<CloseEditingFileMessage>,
	IRecipient<ConfirmUpdateMessage>,
	IRecipient<OpenAtTargetMessage>,
	IRecipient<SessionAutoLockedMessage>,
	IRecipient<ShowContentSearchMessage>,
	IRecipient<ShowInEditorMessage>,
	IRecipient<ShowNoteMessage>,
	IRecipient<ShowProgressBarMessage>
{
	#region Properties
	/// <inheritdoc cref="IAutoLockService" />
	public IAutoLockService AutoLock { get; }

	/// <summary>
	/// The panel that searches the contents of the files; it lives and ends with the window.
	/// </summary>
	public ContentSearchViewModel ContentSearch => _contentSearch ??= _viewModelFactory.CreateViewModel<ContentSearchViewModel>();

	/// <summary>
	/// The tabs of the files open in the editor.
	/// </summary>
	public EditingFilesViewModel EditingFiles { get; }

	/// <summary>
	/// Information in the lower left corner.
	/// </summary>
	[ObservableProperty]
	public partial string? HierarchySummary { get; set; }

	/// <summary>
	/// Rows to highlight where the view shows them.
	/// </summary>
	public IObservable<ExplorerNodeViewModelBase> HighlightSignal => _highlightSignal;

	/// <summary>
	/// Controls the progress bar for an action.
	/// </summary>
	[ObservableProperty]
	public partial bool IsActionInProgress { get; set; }

	/// <inheritdoc cref="ISessionMultipleSelection.IsCheckAll" />
	public bool IsCheckAll
	{
		get => _sessionMultipleSelection.IsCheckAll;
		private set => SetProperty(
			IsCheckAll,
			value,
			_sessionMultipleSelection,
			static (selection, isCheckAll) => selection.IsCheckAll = isCheckAll);
	}

	/// <summary>
	/// <c>True</c> when the left drawer should be opened.
	/// </summary>
	[ObservableProperty]
	public partial bool IsLeftDrawerOpened { get; set; }

	/// <inheritdoc cref="ISessionMultipleSelection.IsMultipleSelection" />
	public bool IsMultipleSelection
	{
		get => _sessionMultipleSelection.IsMultipleSelection;
		private set
		{
			if (!SetProperty(
				IsMultipleSelection,
				value,
				_sessionMultipleSelection,
				static (selection, isMultipleSelection) => selection.IsMultipleSelection = isMultipleSelection))
			{
				return;
			}

			DeleteCommand.NotifyCanExecuteChanged();

			SetCheckAllCommand.NotifyCanExecuteChanged();
		}
	}

	/// <inheritdoc cref="ISessionReadOnlyMode.IsReadOnly" />
	public bool IsReadOnly
	{
		get => _sessionReadOnlyMode.IsReadOnly;
		set
		{
			if (!SetProperty(
				_sessionReadOnlyMode.IsReadOnly,
				value,
				_sessionReadOnlyMode,
				static (mode, isReadOnly) => mode.IsReadOnly = isReadOnly))
			{
				return;
			}

			AddCommand.NotifyCanExecuteChanged();

			DeleteCommand.NotifyCanExecuteChanged();

			_messenger.Send(new EditorReadOnlyModeChangedMessage(value));

			_logger.LogDebug(
				$@"""{nameof(IsReadOnly)}"" property of ""{nameof(EditorViewModel)}"" has changed to ""{value}""");
		}
	}

	/// <summary>
	/// <c>True</c> when the right side sheet should be opened.
	/// </summary>
	[ObservableProperty]
	public partial bool IsRightSideSheetOpened { get; set; }

	/// <summary>
	/// <c>True</c> while the window of the editor is loaded and visible.
	/// </summary>
	public bool IsWindowShown { get; set; }

	/// <summary>
	/// Width of the navigation column.
	/// </summary>
	[ObservableProperty]
	public partial double NavigationColumnWidth { get; set; }

	/// <inheritdoc cref="RightSideSheetContentKind" />
	[ObservableProperty]
	public partial RightSideSheetContentKind RightSideSheetContent { get; set; }

	/// <summary>
	/// Paths of the rows for the tree to bring into view, from the top of the tree to the row.
	/// </summary>
	public IObservable<IReadOnlyList<ExplorerNodeViewModelBase>> ScrollSignal => _scrollSignal;

	/// <inheritdoc cref="HierarchySearchViewModel" />
	public HierarchySearchViewModel Search { get; }

	/// <summary>
	/// The row selected in <see cref="_nodes" />.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
	[NotifyCanExecuteChangedFor(nameof(ResetSelectedObjectCommand))]
	public partial ExplorerNodeViewModelBase? SelectedNode { get; set; }

	/// <summary>
	/// Rows of <see cref="_nodes" /> that the name filter of the tree shows.
	/// </summary>
	public ReadOnlyObservableCollection<ExplorerNodeViewModelBase> ShownNodes => _shownNodes;

	/// <summary>
	/// Objects for the tree to bring into view, select and highlight, some with their notes.
	/// </summary>
	public IObservable<ShownObject> ShowSignal => _showSignal;

	/// <summary>
	/// The current width of the window.
	/// </summary>
	[ObservableProperty]
	public partial double ViewWidth { get; set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="IsActionInProgress" /> changes.
	/// </summary>
	/// <remarks>
	/// An action reports from any thread, while the buttons of a command learn of its change only on the UI thread.
	/// </remarks>
	partial void OnIsActionInProgressChanged(bool value) => _dispatcher.Post(NotifyActionCommandsCanExecuteChanged);

	/// <summary>
	/// Called when <see cref="IsLeftDrawerOpened" /> changes.
	/// </summary>
	partial void OnIsLeftDrawerOpenedChanged(bool value)
	{
		SeedBrokenSamplesCommand.NotifyCanExecuteChanged();

		SeedClipboardHistoryCommand.NotifyCanExecuteChanged();

		SeedLargeSamplesCommand.NotifyCanExecuteChanged();

		SeedSamplesCommand.NotifyCanExecuteChanged();

		ShowFavoritesCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Called when <see cref="IsRightSideSheetOpened" /> changes.
	/// </summary>
	partial void OnIsRightSideSheetOpenedChanged(bool value)
	{
		if (value)
		{
			return;
		}

		RightSideSheetContent = RightSideSheetContentKind.None;
	}

	/// <summary>
	/// Called when <see cref="RightSideSheetContent" /> changes.
	/// </summary>
	partial void OnRightSideSheetContentChanged(RightSideSheetContentKind oldValue, RightSideSheetContentKind newValue)
	{
		if (oldValue == RightSideSheetContentKind.CopyHistory)
		{
			CloseCopyHistoryList();
		}

		if (newValue != RightSideSheetContentKind.CopyHistory)
		{
			return;
		}

		OpenCopyHistoryList();
	}

	/// <summary>
	/// Called when <see cref="SelectedNode" /> changes.
	/// </summary>
	partial void OnSelectedNodeChanging(ExplorerNodeViewModelBase? oldValue, ExplorerNodeViewModelBase? newValue)
	{
		// The tree clears only the rows it has shown, while one object at most stays selected.
		oldValue?.IsSelected = false;
	}

	/// <summary>
	/// Called when <see cref="ViewWidth" /> changes.
	/// </summary>
	partial void OnViewWidthChanged(double value)
	{
		if (NavigationColumnHelper.FitWidth(NavigationColumnWidth, value) is not { } width)
		{
			return;
		}

		NavigationColumnWidth = width;
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Changes the password of a folder.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanChangePassword))]
	internal Task ChangePasswordAsync(FolderDto? dto)
	{
		if (dto is null)
		{
			return Task.CompletedTask;
		}

		return _protectionScenarios.ChangePasswordAsync(dto);
	}

	/// <summary>
	/// Decrypts the files in a folder.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanDecryptFolder))]
	internal Task DecryptFolderAsync(FolderDto? dto)
	{
		if (dto is null)
		{
			return Task.CompletedTask;
		}

		return _protectionScenarios.DecryptFolderAsync(dto);
	}

	/// <summary>
	/// Displays the note editing dialog box.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanEditNote))]
	internal async Task EditNoteAsync(ExplorerItemDtoBase? dto)
	{
		if (dto is null)
		{
			return;
		}

		_logger.LogInformation("Editing a note of an object using dialog");

		TextInputResult result = await _textInputPrompt.RequestMultilineTextAsync(
			_noteReader.ReadNote(dto),
			dto.Name,
			isSensitive: dto.EncryptionStatus != EncryptionStatus.None)
			.ConfigureAwait(true);

		if (!result.IsConfirmed)
		{
			return;
		}

		await _noteEditor
			.EditAsync(dto, result.Value)
			.ConfigureAwait(false);
	}

	/// <summary>
	/// Encrypts the files in a folder.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanEncryptFolder))]
	internal Task EncryptFolderAsync(FolderDto? dto)
	{
		if (dto is null)
		{
			return Task.CompletedTask;
		}

		return _protectionScenarios.EncryptFolderAsync(dto);
	}

	/// <summary>
	/// Executes the file in the operating system.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanBeEditedOrExecuted))]
	internal async Task ExecuteFileAsync(FileDto? dto)
	{
		if (dto is null)
		{
			return;
		}

		if (!await _fileExecution
			.ConfirmAsync(dto)
			.ConfigureAwait(true))
		{
			return;
		}

		if (dto.EncryptionStatus == EncryptionStatus.Encrypted && !await ShowFileContentsCoreAsync(dto).ConfigureAwait(true))
		{
			return;
		}

		await _fileExecution
			.ExecuteAsync(dto, IsReadOnly)
			.ConfigureAwait(true);
	}

	/// <summary>
	/// Hides all file contents.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanHideAllFileContents))]
	internal async Task HideAllFileContentsAsync()
	{
		if (!await _protectionScenarios
			.HideAllContentsAsync()
			.ConfigureAwait(true))
		{
			return;
		}

		HideAllFileContentsCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Hides file contents.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanHideFileContents))]
	internal async Task HideFileContentsAsync(FileDto? dto)
	{
		if (dto is null || !await _protectionScenarios
			.HideFileContentsAsync(dto)
			.ConfigureAwait(true))
		{
			return;
		}

		HideAllFileContentsCommand.NotifyCanExecuteChanged();
	}

	/// <inheritdoc cref="IProtectionScenarios.HideFolderContentsAsync" />
	[RelayCommand(CanExecute = nameof(CanHideFolderContents))]
	internal async Task HideFolderContentsAsync(FolderDto? dto)
	{
		if (dto is null || !await _protectionScenarios
			.HideFolderContentsAsync(dto)
			.ConfigureAwait(true))
		{
			return;
		}

		HideAllFileContentsCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Imports data.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanImport))]
	internal async Task ImportAsync()
	{
		if (await _import
			.ImportAsync(Hierarchy)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		// The search could hide what was imported.
		Search.Clear();

		if (result.Variant == ImportMode.Replace)
		{
			IsRightSideSheetOpened = false;

			_contentSearch?.Clear();

			// The replaced objects may have been shown.
			HideAllFileContentsCommand.NotifyCanExecuteChanged();
		}

		AddHierarchy(result.Imported.Items);

		_notification.ShowInformationSnackbar(Strings.DataImportCompleted);
	}

	/// <summary>
	/// Resets the <see cref="SelectedNode" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanResetSelectedObject))]
	internal void ResetSelectedObject()
	{
		if (SelectedNode is null)
		{
			return;
		}

		SelectedNode.IsSelected = false;

		SelectedNode = null;
	}

	/// <summary>
	/// Asks the application to start again once it stops.
	/// </summary>
	[RelayCommand]
	internal void RestartApplication() => _messenger.Send(new RestartAppMessage());

	/// <summary>
	/// Sets <see cref="FileDto.IsFavorite" /> value.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSetFavorite))]
	internal async Task SetFavoriteAsync(FileDto? dto)
	{
		if (dto is null)
		{
			return;
		}

		dto.IsFavorite = !dto.IsFavorite;

		try
		{
			await _propertyWriter
				.UpdateIsFavoriteAsync(dto)
				.ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			_dbFailureReporter.Report(ex, Strings.FailedToChangeFavorite);
		}
	}

	/// <summary>
	/// Displays the "Favorites" window.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanShowFavorites))]
	internal void ShowFavorites()
	{
		CloseCopyHistoryList();

		_sessionEditorTabs.EditorTabs = EditingFiles.State;

		_mainWindowLauncher.SwitchToFavorites();

		Hierarchy
			.GetFilesBy(x => x.IsEditing)
			.ForEach(EditingFiles.CloseEditor);
	}

	/// <summary>
	/// Shows the file contents in a folder.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanShowFolderContents))]
	internal async Task ShowFolderContentsAsync(FolderDto? dto)
	{
		if (dto is null || !await _protectionScenarios
			.ShowFolderContentsAsync(dto)
			.ConfigureAwait(true))
		{
			return;
		}

		HideAllFileContentsCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Displays the add object dialog box.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanAdd))]
	private async Task AddAsync(FolderDto? parent)
	{
		_logger.LogInformation("Adding an object using a dialog");

		if (await _dialogService
			.ShowEntityCreationAsync(parent?.Name)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await AddCoreAsync(
			result.Name,
			result.Type,
			parent).ConfigureAwait(false);
	}

	/// <summary>
	/// Clears current right side sheet content.
	/// </summary>
	[RelayCommand]
	private async Task ClearRightSideSheetAsync()
	{
		if (RightSideSheetContent == RightSideSheetContentKind.None)
		{
			return;
		}

		if (RightSideSheetContent == RightSideSheetContentKind.CopyHistory)
		{
			if (_copyHistory.ItemIds.Count == 0 || !await _confirmationPrompt
				.RequestYesCancelAsync($"{Strings.Clear}?")
				.ConfigureAwait(true))
			{
				return;
			}

			_copyHistoryCleaner.Clear();
		}
		else if (RightSideSheetContent == RightSideSheetContentKind.ExecutingFiles)
		{
			if (ExecutingFiles.Count == 0 || !await _confirmationPrompt
				.RequestYesCancelAsync($"{Strings.CloseAllFiles}?")
				.ConfigureAwait(true))
			{
				return;
			}

			ExecutingFiles
				.ToArray()
				.ForEach(CloseExecutingFile);
		}
	}

	/// <summary>
	/// Closes a file that is being edited or executed.
	/// </summary>
	[RelayCommand]
	private void CloseOpenedFile(FileDto? dto)
	{
		if (dto is null)
		{
			return;
		}

		_openFilesCloser.Close([dto]);
	}

	/// <summary>
	/// Closes the right side sheet.
	/// </summary>
	[RelayCommand]
	private void CloseRightSideSheet() => IsRightSideSheetOpened = false;

	/// <summary>
	/// Collapses all folders in <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	[RelayCommand]
	private Task CollapseAllFoldersAsync() => ExpandCollapseAllFoldersAsync(false);

	/// <inheritdoc cref="IContentCopier.CopyAsync" />
	[RelayCommand(CanExecute = nameof(CanCopyContent))]
	private async Task CopyContentByContextMenuAsync(FileDto? dto)
	{
		if (dto is null)
		{
			return;
		}

		if (!await _contentCopier
			.CopyAsync(dto, showAtOnce: true)
			.ConfigureAwait(true))
		{
			return;
		}

		Highlight(dto);
	}

	/// <summary>
	/// Copies the name of an object to the clipboard.
	/// </summary>
	[RelayCommand]
	private void CopyName(ExplorerItemDtoBase? dto)
	{
		try
		{
			if (dto is null)
			{
				return;
			}

			_exceptionHandler.Watch(_clipboardWriter.WriteTextAsync(dto.Name, isSensitive: false));

			Highlight(dto);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}

	/// <summary>
	/// Displays the delete object dialog box.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanDelete))]
	private async Task DeleteAsync(ExplorerItemDtoBase? dto)
	{
		// In the multiple selection mode the toolbar deletes the checked objects; the menu of a row deletes its row.
		if (dto is null && IsMultipleSelection)
		{
			await DeleteCheckedAsync().ConfigureAwait(false);

			return;
		}

		ExplorerItemDtoBase? toBeDeleted = dto ?? SelectedNode?.Model;

		if (toBeDeleted is null)
		{
			return;
		}

		_logger.LogInformation("Deleting an object using a dialog");

		string action = toBeDeleted switch
		{
			FileDto file when file.IsOpened() => Strings.CloseTheFileAndDelete,
			FolderDto folder when folder.Children.ContainsFileBy(IsOpened) => Strings.CloseTheFilesAndDelete,
			_ => Strings.Delete
		};

		if (!await _confirmationPrompt
			.RequestYesNoAsync($"{action} {QuoteBuilder.Build(toBeDeleted.Name)}?")
			.ConfigureAwait(true))
		{
			return;
		}

		// The open files are closed next.
		await DeleteCoreAsync(toBeDeleted).ConfigureAwait(false);
	}

	/// <inheritdoc cref="EditingFilesViewModel.OpenInEditor" />
	[RelayCommand(CanExecute = nameof(CanBeEditedOrExecuted))]
	private async Task EditFileAsync(FileDto? dto)
	{
		if (dto is null)
		{
			return;
		}

		if (dto.EncryptionStatus == EncryptionStatus.Encrypted && !await ShowFileContentsCoreAsync(dto).ConfigureAwait(true))
		{
			return;
		}

		EditingFiles.OpenInEditor(dto);
	}

	/// <summary>
	/// Expands all folders in <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	[RelayCommand]
	private Task ExpandAllFoldersAsync() => ExpandCollapseAllFoldersAsync(true);

	/// <summary>
	/// Exports the checked objects, or every object when none is checked.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanExport))]
	private Task ExportAsync()
	{
		// The folders on the way go along: an encrypted file needs the key its folder keeps.
		IReadOnlySet<Guid> ids = _checkMarks.GetCheckedWithParents(Hierarchy);

		return ids.Count > 0
			? _dataExporter.ExportPartAsync(Hierarchy, ids)
			: _dataExporter.ExportDataAsync(Hierarchy);
	}

	/// <summary>
	/// Displays the rename object dialog box.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanRename))]
	private async Task RenameAsync(ExplorerItemDtoBase? dto)
	{
		if (dto is null)
		{
			return;
		}

		_logger.LogInformation("Renaming an object using dialog");

		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = ObjectHeaderBuilder.Build(Strings.Rename, dto.Name),
			Key = dto.Name,
			KeyHint = Strings.Name
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } pair)
		{
			return;
		}

		await _hierarchyEditor
			.RenameAsync(dto, pair.Key)
			.ConfigureAwait(false);
	}

	/// <summary>
	/// Starts the auto-lock countdown over from the delay currently in the settings.
	/// </summary>
	[RelayCommand]
	private void RestartAutoLock() => _autoLockControl.RestartAutoLock();

	/// <summary>
	/// Adds a run of broken sample objects to the database and the tree.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSeedSamples))]
	private Task SeedBrokenSamplesAsync() => SeedAsync(_seeding.SeedBrokenSamplesAsync);

	/// <summary>
	/// Adds entries made up for trying the clipboard history to it.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSeedClipboardHistory))]
	private Task SeedClipboardHistoryAsync()
	{
		IsLeftDrawerOpened = false;

		return _seeding.SeedClipboardHistoryAsync();
	}

	/// <summary>
	/// Adds a run of many sample objects with large contents to the database and the tree.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSeedSamples))]
	private Task SeedLargeSamplesAsync() => SeedAsync(_seeding.SeedLargeSamplesAsync);

	/// <summary>
	/// Adds a run of sample objects to the database and the tree.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSeedSamples))]
	private Task SeedSamplesAsync() => SeedAsync(_seeding.SeedSamplesAsync);

	/// <summary>
	/// Selects a row of the tree.
	/// </summary>
	[RelayCommand]
	private void SelectObject(ExplorerNodeViewModelBase? node)
	{
		if (node is null)
		{
			return;
		}

		SelectNode(node);
	}

	/// <summary>
	/// Checks every object the tree shows, or unchecks every object.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSetCheckAll))]
	private void SetCheckAll(bool isCheckAll)
	{
		if (!isCheckAll)
		{
			UncheckAll();

			return;
		}

		IsCheckAll = true;

		_checkMarks.CheckShown(Hierarchy, Search.Filter);
	}

	/// <summary>
	/// Shows the check boxes of the tree, or hides them and unchecks every object.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanSetMultipleSelection))]
	private void SetMultipleSelection(bool isMultipleSelection)
	{
		IsMultipleSelection = isMultipleSelection;

		if (isMultipleSelection)
		{
			return;
		}

		UncheckAll();
	}

	/// <summary>
	/// Controls the display of the copy history in right side sheet.
	/// </summary>
	[RelayCommand]
	private void ShowCopyHistory() => SwitchRightSideSheetContent(RightSideSheetContentKind.CopyHistory);

	/// <summary>
	/// Controls the display of the executing files in right side sheet.
	/// </summary>
	[RelayCommand]
	private void ShowExecutingFiles()
	{
		SwitchRightSideSheetContent(RightSideSheetContentKind.ExecutingFiles);
	}

	/// <inheritdoc cref="IProtectionScenarios.ShowFileContentsAsync" />
	[RelayCommand(CanExecute = nameof(CanShowFileContents))]
	private Task ShowFileContentsAsync(FileDto? dto)
	{
		if (dto is null)
		{
			return Task.CompletedTask;
		}

		return ShowFileContentsCoreAsync(dto);
	}

	/// <summary>
	/// Displays the hotkey editor.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanShowHotkeysEditor))]
	private Task ShowHotkeysEditorAsync(FileDto? dto)
	{
		if (dto is null)
		{
			return Task.CompletedTask;
		}

		return _hotkeysEditing.EditAsync(dto, Hierarchy);
	}

	/// <inheritdoc cref="ShowObject" />
	[RelayCommand]
	private void ShowInList(Guid id) => ShowObject(id);

	/// <summary>
	/// Shows a properties view.
	/// </summary>
	[RelayCommand]
	private Task ShowPropertiesAsync(ExplorerItemDtoBase? dto)
	{
		if (dto is null)
		{
			return Task.CompletedTask;
		}

		return _dialogService.ShowPropertiesAsync(dto.Name, GetPropertyDescriptions(dto, _timeProvider.LocalTimeZone));
	}

	/// <summary>
	/// Shows application settings.
	/// </summary>
	[RelayCommand]
	private async Task ShowSettingsAsync()
	{
		IsLeftDrawerOpened = false;

		_logger.LogInformation("Show settings");

		await _dialogService
			.ShowSettingsAsync()
			.ConfigureAwait(true);

		if (await _settingsCommit
			.EndAsync()
			.ConfigureAwait(true) is not { } saved)
		{
			return;
		}

		IsClipboardHistoryEnabled = saved.TrackClipboardHistory;
	}

	/// <inheritdoc cref="ICheckMarks.Toggle" />
	[RelayCommand]
	private void ToggleCheck(ExplorerItemDtoBase? dto)
	{
		if (dto is null)
		{
			return;
		}

		_checkMarks.Toggle(dto);
	}
	#endregion

	#region Data
	/// <inheritdoc cref="IAutoLockControl" />
	private readonly IAutoLockControl _autoLockControl;

	/// <inheritdoc cref="ICheckMarks" />
	private readonly ICheckMarks _checkMarks;

	/// <inheritdoc cref="IClipboardTextWriter" />
	private readonly IClipboardTextWriter _clipboardWriter;

	/// <inheritdoc cref="IConfirmationPrompt" />
	private readonly IConfirmationPrompt _confirmationPrompt;

	/// <inheritdoc cref="IContentCopier" />
	private readonly IContentCopier _contentCopier;

	/// <inheritdoc cref="ICopyHistoryCleaner" />
	private readonly ICopyHistoryCleaner _copyHistoryCleaner;

	/// <inheritdoc cref="IDataExporter" />
	private readonly IDataExporter _dataExporter;

	/// <inheritdoc cref="IDbFailureReporter" />
	private readonly IDbFailureReporter _dbFailureReporter;

	/// <inheritdoc cref="IDeletionScenario" />
	private readonly IDeletionScenario _deletion;

	/// <inheritdoc cref="IDialogCloser" />
	private readonly IDialogCloser _dialogCloser;

	/// <inheritdoc cref="IDialogService" />
	private readonly IDialogService _dialogService;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="IFileExecutionScenario" />
	private readonly IFileExecutionScenario _fileExecution;

	/// <inheritdoc cref="IHierarchyEditor" />
	private readonly IHierarchyEditor _hierarchyEditor;

	/// <inheritdoc cref="HighlightSignal" />
	private readonly Subject<ExplorerNodeViewModelBase> _highlightSignal = new();

	/// <inheritdoc cref="IHotkeysEditingScenario" />
	private readonly IHotkeysEditingScenario _hotkeysEditing;

	/// <inheritdoc cref="IImportScenario" />
	private readonly IImportScenario _import;

	/// <inheritdoc cref="IMainWindowActivator" />
	private readonly IMainWindowActivator _mainWindowActivator;

	/// <inheritdoc cref="IMainWindowLauncher" />
	private readonly IMainWindowLauncher _mainWindowLauncher;

	/// <inheritdoc cref="Lock" />
	private readonly Lock _mutex = new();

	/// <summary>
	/// Rows of the tree that show the objects of <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	private readonly ReadOnlyObservableCollection<ExplorerNodeViewModelBase> _nodes;

	/// <inheritdoc cref="INoteEditor" />
	private readonly INoteEditor _noteEditor;

	/// <inheritdoc cref="INoteReader" />
	private readonly INoteReader _noteReader;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IOpenFilesCloser" />
	private readonly IOpenFilesCloser _openFilesCloser;

	/// <inheritdoc cref="IEntityPropertyWriter" />
	private readonly IEntityPropertyWriter _propertyWriter;

	/// <inheritdoc cref="IProtectionScenarios" />
	private readonly IProtectionScenarios _protectionScenarios;

	/// <inheritdoc cref="ScrollSignal" />
	private readonly Subject<IReadOnlyList<ExplorerNodeViewModelBase>> _scrollSignal = new();

	/// <inheritdoc cref="ISeedingScenarios" />
	private readonly ISeedingScenarios _seeding;

	/// <inheritdoc cref="ISessionEditorTabs" />
	private readonly ISessionEditorTabs _sessionEditorTabs;

	/// <inheritdoc cref="ISessionMultipleSelection" />
	private readonly ISessionMultipleSelection _sessionMultipleSelection;

	/// <inheritdoc cref="ISessionReadOnlyMode" />
	private readonly ISessionReadOnlyMode _sessionReadOnlyMode;

	/// <inheritdoc cref="ISessionTreeState" />
	private readonly ISessionTreeState _sessionTreeState;

	/// <inheritdoc cref="ISettingsCommit" />
	private readonly ISettingsCommit _settingsCommit;

	/// <inheritdoc cref="ShownNodes" />
	private readonly ReadOnlyObservableCollection<ExplorerNodeViewModelBase> _shownNodes;

	/// <inheritdoc cref="ShowSignal" />
	private readonly Subject<ShownObject> _showSignal = new();

	/// <inheritdoc cref="ITextInputPrompt" />
	private readonly ITextInputPrompt _textInputPrompt;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// Number of operations showing the progress bar.
	/// </summary>
	private int _actionsInProgress;

	/// <inheritdoc cref="ContentSearch" />
	private ContentSearchViewModel? _contentSearch;
	#endregion

	#region Constructors
	/// <summary>
	/// Builds the rows of the tree, filters them by the search and keeps their expanded and selected states.
	/// </summary>
	public EditorViewModel(
		EditingFilesViewModel editingFiles,
		IAppSettingsStore settingsStore,
		IAutoLockControl autoLockControl,
		IAutoLockService autoLock,
		ICheckMarks checkMarks,
		IClipboardTextWriter clipboardWriter,
		IConfirmationPrompt confirmationPrompt,
		IContentCopier contentCopier,
		ICopyHistory copyHistory,
		ICopyHistoryCleaner copyHistoryCleaner,
		IDataExporter dataExporter,
		IDbFailureReporter dbFailureReporter,
		IDeletionScenario deletion,
		IDialogCloser dialogCloser,
		IDialogService dialogService,
		IDispatcherAccessor dispatcher,
		IEntityPropertyWriter propertyWriter,
		IExecutingFiles executingFiles,
		IFileExecutionScenario fileExecution,
		IHierarchyEditor hierarchyEditor,
		IHotkeysEditingScenario hotkeysEditing,
		IImportScenario import,
		ILogger logger,
		IMainWindowActivator mainWindowActivator,
		IMainWindowLauncher mainWindowLauncher,
		IMessenger messenger,
		INoteEditor noteEditor,
		INoteReader noteReader,
		INotificationService notification,
		IOpenFilesCloser openFilesCloser,
		IProtectionScenarios protectionScenarios,
		ISecondaryWindowLauncher secondaryWindowLauncher,
		ISeedingScenarios seeding,
		ISessionEditorTabs sessionEditorTabs,
		ISessionHierarchy sessionHierarchy,
		ISessionMultipleSelection sessionMultipleSelection,
		ISessionReadOnlyMode sessionReadOnlyMode,
		ISessionTreeState sessionTreeState,
		ISettingsCommit settingsCommit,
		ITaskExceptionHandler exceptionHandler,
		ITextInputPrompt textInputPrompt,
		IViewModelFactory viewModelFactory,
		TimeProvider timeProvider) : base(
			settingsStore,
			copyHistory,
			executingFiles,
			logger,
			messenger,
			secondaryWindowLauncher,
			sessionHierarchy,
			exceptionHandler,
			viewModelFactory)
	{
		AutoLock = autoLock;

		EditingFiles = editingFiles;

		// The search lives and ends with the window; the container would keep a disposable transient to the end of the app.
		Search = new HierarchySearchViewModel(sessionHierarchy, timeProvider);

		_autoLockControl = autoLockControl;

		_checkMarks = checkMarks;

		_clipboardWriter = clipboardWriter;

		_confirmationPrompt = confirmationPrompt;

		_contentCopier = contentCopier;

		_copyHistoryCleaner = copyHistoryCleaner;

		_dataExporter = dataExporter;

		_dbFailureReporter = dbFailureReporter;

		_deletion = deletion;

		_dialogCloser = dialogCloser;

		_dialogService = dialogService;

		_dispatcher = dispatcher;

		_fileExecution = fileExecution;

		_hierarchyEditor = hierarchyEditor;

		_hotkeysEditing = hotkeysEditing;

		_import = import;

		_mainWindowActivator = mainWindowActivator;

		_mainWindowLauncher = mainWindowLauncher;

		_noteEditor = noteEditor;

		_noteReader = noteReader;

		_notification = notification;

		_openFilesCloser = openFilesCloser;

		_propertyWriter = propertyWriter;

		_protectionScenarios = protectionScenarios;

		_seeding = seeding;

		_sessionEditorTabs = sessionEditorTabs;

		_sessionMultipleSelection = sessionMultipleSelection;

		_sessionReadOnlyMode = sessionReadOnlyMode;

		_sessionTreeState = sessionTreeState;

		_settingsCommit = settingsCommit;

		_textInputPrompt = textInputPrompt;

		_timeProvider = timeProvider;

		// The filter comes after the disposal, so a row it hides stays alive until its object leaves the tree.
		Hierarchy
			.ToObservableChangeSet()
			.Transform(x => ExplorerNodeViewModelBase.Create(
				x,
				Search.Changes,
				sessionTreeState))
			.DisposeMany()
			.Bind(out _nodes)
			// DynamicData 9.5.0 misplaces the shown rows after a hidden row is inserted in the middle; the tree only
			// appends, removes and clears.
			.Filter(
				Search.Changes,
				static (filter, row) => filter.Shows(row.Model.Id))
			.Bind(out _shownNodes)
			.Subscribe()
			.DisposeWith(_disposables);

		// The first filter shows every object as the tree already does.
		Search
			.Changes
			.Skip(1)
			.Subscribe(ApplyFilter)
			.DisposeWith(_disposables);

		// The expanded folders and the selected object of the tree are kept for the next start.
		_nodes
			.MergeManyInTree(x => x.WhenPropertyChanged(y => y.IsExpanded, notifyOnInitialValue: false))
			.Subscribe(x => SaveIsExpanded(x.Sender.Model.Id, x.Value))
			.DisposeWith(_disposables);

		_nodes
			.MergeManyInTree(x => x.WhenPropertyChanged(y => y.IsSelected, notifyOnInitialValue: false))
			.Subscribe(x => SaveIsSelected(x.Sender.Model, x.Value))
			.DisposeWith(_disposables);

		Hierarchy
			.ToObservableChangeSet()
			.Count()
			.Subscribe(OnHierarchyCountChanged)
			.DisposeWith(_disposables);

		// The search goes after the rows that follow its filter.
		Search.DisposeWith(_disposables);

		// The signals go last, after everything that raises them.
		_disposables.Add(_highlightSignal);

		_disposables.Add(_scrollSignal);

		_disposables.Add(_showSignal);

		UpdateHierarchySummary();
	}
	#endregion

	#region Methods
	/// <summary>
	/// Restores the navigation column and the read-only mode from the stored settings, if any; a width that was never
	/// stored or cannot size a view is the default one for a window <paramref name="windowWidth" /> wide.
	/// </summary>
	public void Initialize(EditorWindowSettings? windowSettings, double windowWidth)
	{
		if (windowSettings is not null && ViewLengthHelper.IsUsable(windowSettings.NavigationColumnWidth))
		{
			NavigationColumnWidth = windowSettings.NavigationColumnWidth;
		}
		else
		{
			SetDefaultNavigationColumnWidth(windowWidth);
		}

		if (windowSettings is not null)
		{
			IsReadOnly = windowSettings.IsReadOnly;
		}
	}

	/// <inheritdoc />
	public void Receive(CheckMarksChangedMessage message)
	{
		foreach (ExplorerNodeViewModelBase node in _nodes
			.Flatten(static x => x.Children)
			.Where(x => message.Ids.Contains(x.Model.Id)))
		{
			node.NotifyIsCheckedChanged();
		}

		DeleteCommand.NotifyCanExecuteChanged();
	}

	/// <inheritdoc />
	public void Receive(CloseEditingFileMessage message) => EditingFiles.CloseTabFromOutside(message.File);

	/// <inheritdoc />
	public void Receive(ConfirmUpdateMessage message)
	{
		message.Reply(_confirmationPrompt.RequestYesNoAsync(message.Text));
	}

	/// <inheritdoc />
	public void Receive(OpenAtTargetMessage message) => EditingFiles.OpenInEditor(message.File);

	/// <inheritdoc />
	public void Receive(SessionAutoLockedMessage message) => _exceptionHandler.Watch(LockAsync());

	/// <inheritdoc />
	public void Receive(ShowContentSearchMessage message)
	{
		_mainWindowActivator.ActivateMainWindow();

		// An open dialog waits for its answer, as it does for the keys of the window itself.
		if (_dialogCloser.FindShownDialog(DialogHostIdentifiers.Main) is not null)
		{
			return;
		}

		ContentSearch.ShowWithText(message.Text);
	}

	/// <inheritdoc />
	public void Receive(ShowInEditorMessage message) => ShowObject(message.Id);

	/// <inheritdoc />
	public void Receive(ShowNoteMessage message) => ShowObject(message.ItemId, new TextPlace(message.Start, message.Length));

	/// <inheritdoc />
	public void Receive(ShowProgressBarMessage message)
	{
		// Operations can nest, so the bar stays until the last of them ends.
		lock (_mutex)
		{
			_actionsInProgress += message.IsVisible ? 1 : -1;

			IsActionInProgress = _actionsInProgress > 0;
		}
	}

	/// <summary>
	/// Selects again the row of the object the tree keeps selected; selecting it again saves nothing.
	/// </summary>
	public void RestoreSelection()
	{
		if (Hierarchy.FindBy(x => _sessionTreeState.IsSelected(x.Id)) is not { } selected
			|| _nodes.FindNode(selected) is not { } node)
		{
			return;
		}

		SelectNode(node);
	}

	/// <summary>
	/// Adds <see cref="ExplorerItemBase" /> to the database and <see cref="ExplorerItemDtoBase" /> to the <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	internal async Task<ExplorerItemDtoBase?> AddCoreAsync(
		string name,
		EntityKind kind,
		FolderDto? parent)
	{
		ExplorerItemDtoBase? dto = await _hierarchyEditor
			.AddAsync(name, kind, parent, Hierarchy)
			.ConfigureAwait(true);

		if (dto is not null)
		{
			// The search could hide what was added.
			Search.Clear();

			// The folder opens to show what was added to it.
			if (parent is not null && _nodes.FindNode(parent) is { } folder)
			{
				folder.IsExpanded = true;
			}

			// A checked folder holds an unchecked object now.
			if (parent is not null)
			{
				_checkMarks.Refresh(parent);
			}

			UpdateHierarchySummary();
		}

		return dto;
	}

	/// <summary>
	/// Deletes an object from the database and from <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	internal async Task<bool> DeleteCoreAsync(ExplorerItemDtoBase dto)
	{
		FolderDto? parent = dto.Parent;

		if (!await _deletion
			.DeleteAsync(dto, Hierarchy)
			.ConfigureAwait(true))
		{
			return false;
		}

		// The folder may hold only checked objects, or nothing checked, now.
		if (parent is not null)
		{
			_checkMarks.Refresh(parent);
		}

		UpdateHierarchySummary();

		// The deleted object may have been the last one shown.
		HideAllFileContentsCommand.NotifyCanExecuteChanged();

		return true;
	}

	/// <summary>
	/// Expands or collapses all folders in <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	internal Task ExpandCollapseAllFoldersAsync(bool isExpanded)
	{
		// All folders means those the search hides too.
		Search.Clear();

		if (!isExpanded)
		{
			ResetSelectedObject();
		}

		ExplorerNodeViewModelBase[] folders =
		[
			.. Hierarchy
				.GetFolders()
				.Select(_nodes.FindNode)
				.OfType<ExplorerNodeViewModelBase>()
				.Where(x => x.IsExpanded != isExpanded)
		];

		if (folders.IsEmpty())
		{
			return Task.CompletedTask;
		}

		return folders.ForEachAsync(x => x.IsExpanded = isExpanded, Environment.ProcessorCount);
	}

	/// <summary>
	/// Refreshes the command that hides everything and keeps the auto-lock countdown
	/// in step with the decrypted contents.
	/// </summary>
	internal void NotifyDecryptedContentsChanged()
	{
		HideAllFileContentsCommand.NotifyCanExecuteChanged();

		_autoLockControl.RefreshAutoLock();
	}

	/// <summary>
	/// Sets the default <see cref="NavigationColumnWidth" /> for a window <paramref name="windowWidth" /> wide.
	/// </summary>
	internal void SetDefaultNavigationColumnWidth(double windowWidth)
	{
		NavigationColumnWidth = windowWidth / 3.0;
	}

	/// <summary>
	/// Expands the folders of an object and asks the tree to bring the object into view, select and highlight it, and to open
	/// its note at <paramref name="notePlace" /> if given.
	/// </summary>
	internal void ShowObject(Guid id, TextPlace? notePlace = null)
	{
		if (Hierarchy.FindById(id) is not { } found
			|| _nodes.FindPath(found) is not [.. ExplorerNodeViewModelBase[] folders, _] path)
		{
			return;
		}

		// The search could hide the object.
		Search.Clear();

		foreach (ExplorerNodeViewModelBase folder in folders)
		{
			folder.IsExpanded = true;
		}

		_showSignal.OnNext(new(path, notePlace));
	}

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		base.AfterDispose();

		_contentSearch?.Dispose();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="HideFileContentsCommand" />.
	/// </summary>
	private static bool CanHideFileContents(FileDto? dto)
	{
		return dto is not null && dto.EncryptionStatus == EncryptionStatus.Decrypted;
	}

	/// <summary>
	/// Validates <see cref="HideFolderContentsCommand" />.
	/// </summary>
	private static bool CanHideFolderContents(FolderDto? dto)
	{
		return dto?.EncryptionStatus.IsNotDefault() == true
			&& dto.AnyChild(x => x.EncryptionStatus == EncryptionStatus.Decrypted);
	}

	/// <summary>
	/// Returns a sequence with information on the properties of an object, its dates in <paramref name="timeZone" />.
	/// </summary>
	private static IEnumerable<PropertyDescription> GetPropertyDescriptions(ExplorerItemDtoBase dto, TimeZoneInfo timeZone)
	{
		yield return new(
			Strings.Type,
			dto.Kind switch
			{
				EntityKind.Folder => Strings.Folder,
				EntityKind.File => Strings.File,
				EntityKind.Dataset => Strings.Dataset,
				_ => throw new UnreachableException()
			});

		yield return new(Strings.Name, dto.Name);

		yield return new(Strings.Created, FormatDate(dto.CreatedAt));

		yield return new(Strings.Updated, FormatDate(dto.UpdatedAt));

		// The regional format of the system rather than the language of the interface, as the file manager shows dates.
		string FormatDate(DateTime value)
		{
			return TimeZoneInfo
				.ConvertTimeFromUtc(value, timeZone)
				.ToString("G", CultureInfo.CurrentCulture);
		}
	}

	/// <summary>
	/// <c>True</c> when an object is an open file or a folder that holds one.
	/// </summary>
	private static bool HoldsOpenedFile(ExplorerItemDtoBase dto)
	{
		return dto switch
		{
			FileDto file => file.IsOpened(),
			FolderDto folder => folder.Children.ContainsFileBy(IsOpened)
		};
	}

	/// <inheritdoc cref="FileDto.IsOpened" />
	private static bool IsOpened(FileDto dto) => dto.IsOpened();

	/// <summary>
	/// Adds objects to <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	private void AddHierarchy(IEnumerable<ExplorerItemDtoBase> hierarchy)
	{
		Hierarchy.AddRange(hierarchy);

		UpdateHierarchySummary();
	}

	/// <summary>
	/// Opens the folders on the way to the matches of a new filter, leaves the selected object when the filter hides it,
	/// and otherwise asks the tree to bring its row into view.
	/// </summary>
	private void ApplyFilter(HierarchyFilter filter)
	{
		// A new search starts the checks anew.
		if (IsMultipleSelection)
		{
			UncheckAll();
		}

		foreach (ExplorerNodeViewModelBase folder in Hierarchy
			.GetFolders()
			.Where(x => filter.ExpandedIds.Contains(x.Id))
			.Select(_nodes.FindNode)
			.OfType<ExplorerNodeViewModelBase>())
		{
			folder.IsExpanded = true;
		}

		if (SelectedNode is not { } selected)
		{
			return;
		}

		if (!filter.Shows(selected.Model.Id))
		{
			ResetSelectedObject();

			return;
		}

		_scrollSignal.OnNext(_nodes.FindPath(selected.Model));
	}

	/// <summary>
	/// Validates <see cref="AddCommand" />.
	/// </summary>
	private bool CanAdd() => !IsReadOnly && !IsActionInProgress;

	/// <summary>
	/// <c>True</c> when file can be edited or executed.
	/// </summary>
	private bool CanBeEditedOrExecuted(FileDto? dto)
	{
		return !IsActionInProgress
			&& dto is not null
			&& !IsOpened(dto);
	}

	/// <summary>
	/// Validates <see cref="ChangePasswordCommand" />.
	/// </summary>
	private bool CanChangePassword(FolderDto? dto)
	{
		return !IsReadOnly
			&& !IsActionInProgress
			&& dto is not null
			&& FolderProtectionRules.CanChangePassword(dto);
	}

	/// <summary>
	/// Validates <see cref="CopyContentByContextMenuCommand" />.
	/// </summary>
	private bool CanCopyContent(FileDto? dto) => dto?.IsOpened() == false && !IsActionInProgress;

	/// <summary>
	/// Validates <see cref="DecryptFolderCommand" />.
	/// </summary>
	private bool CanDecryptFolder(FolderDto? dto)
	{
		return !IsReadOnly
			&& !IsActionInProgress
			&& dto is not null
			&& FolderProtectionRules.CanDecrypt(dto);
	}

	/// <summary>
	/// Validates <see cref="DeleteCommand" />.
	/// </summary>
	private bool CanDelete(ExplorerItemDtoBase? dto)
	{
		if (IsReadOnly || IsActionInProgress)
		{
			return false;
		}

		if (dto is not null)
		{
			return true;
		}

		return IsMultipleSelection ? _checkMarks.GetTopmostChecked(Hierarchy).Count > 0 : SelectedNode is not null;
	}

	/// <summary>
	/// Validates <see cref="EditNoteCommand" />.
	/// </summary>
	private bool CanEditNote(ExplorerItemDtoBase? dto)
	{
		return !IsReadOnly
			&& !IsActionInProgress
			&& dto is not null
			&& dto.EncryptionStatus != EncryptionStatus.Encrypted;
	}

	/// <summary>
	/// Validates <see cref="EncryptFolderCommand" />.
	/// </summary>
	private bool CanEncryptFolder(FolderDto? dto)
	{
		return !IsReadOnly
			&& !IsActionInProgress
			&& dto is not null
			&& FolderProtectionRules.CanEncrypt(dto);
	}

	/// <summary>
	/// Validates <see cref="ExportCommand" />.
	/// </summary>
	private bool CanExport() => !IsActionInProgress && Hierarchy.Count > 0;

	/// <summary>
	/// Validates <see cref="HideAllFileContentsCommand" />.
	/// </summary>
	private bool CanHideAllFileContents() => Hierarchy.ContainsBy(x => x.EncryptionStatus == EncryptionStatus.Decrypted);

	/// <summary>
	/// Validates <see cref="ImportCommand" />.
	/// </summary>
	private bool CanImport() => !IsReadOnly && !IsActionInProgress;

	/// <summary>
	/// Validates <see cref="RenameCommand" />.
	/// </summary>
	private bool CanRename(ExplorerItemDtoBase? dto)
	{
		return !IsReadOnly
			&& !IsActionInProgress
			&& dto is not null
			&& (dto is not FileDto file || !file.IsOpened());
	}

	/// <summary>
	/// Validates <see cref="ResetSelectedObjectCommand" />.
	/// </summary>
	private bool CanResetSelectedObject() => SelectedNode is not null;

	/// <summary>
	/// Validates <see cref="SeedClipboardHistoryCommand" />.
	/// </summary>
	private bool CanSeedClipboardHistory() => IsClipboardHistoryEnabled;

	/// <summary>
	/// Validates <see cref="SeedBrokenSamplesCommand" />, <see cref="SeedLargeSamplesCommand" /> and
	/// <see cref="SeedSamplesCommand" />.
	/// </summary>
	private bool CanSeedSamples() => !IsReadOnly && !IsActionInProgress;

	/// <summary>
	/// Validates <see cref="SetCheckAllCommand" />.
	/// </summary>
	private bool CanSetCheckAll() => IsMultipleSelection && CanSetMultipleSelection();

	/// <summary>
	/// Validates <see cref="SetFavoriteCommand" />.
	/// </summary>
	private bool CanSetFavorite() => !IsReadOnly && !IsActionInProgress;

	/// <summary>
	/// Validates <see cref="SetMultipleSelectionCommand" />.
	/// </summary>
	private bool CanSetMultipleSelection() => !IsActionInProgress && Hierarchy.Count > 0;

	/// <summary>
	/// Validates <see cref="ShowFavoritesCommand" />.
	/// </summary>
	private bool CanShowFavorites() => !IsActionInProgress && Hierarchy.ContainsFileBy(x => x.IsFavorite);

	/// <summary>
	/// Validates <see cref="ShowFileContentsCommand" />.
	/// </summary>
	private bool CanShowFileContents(FileDto? dto)
	{
		return !IsActionInProgress
			&& dto is not null
			&& dto.EncryptionStatus == EncryptionStatus.Encrypted;
	}

	/// <summary>
	/// Validates <see cref="ShowFolderContentsCommand" />.
	/// </summary>
	private bool CanShowFolderContents(FolderDto? dto)
	{
		return !IsActionInProgress
			&& dto is not null
			&& dto.EncryptionStatus != EncryptionStatus.None
			&& dto.AnyChild(x => x.EncryptionStatus == EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// Validates <see cref="ShowHotkeysEditorCommand" />.
	/// </summary>
	private bool CanShowHotkeysEditor() => !IsReadOnly && !IsActionInProgress;

	/// <summary>
	/// Deletes the checked objects that lie in no checked folder after one question, and brings their folders in line
	/// with what is left.
	/// </summary>
	private async Task DeleteCheckedAsync()
	{
		IReadOnlyList<ExplorerItemDtoBase> items = _checkMarks.GetTopmostChecked(Hierarchy);

		if (items.Count == 0)
		{
			return;
		}

		_logger.LogInformation("Deleting the checked objects using a dialog");

		string action = items.Any(HoldsOpenedFile) ? Strings.CloseTheFilesAndDelete : Strings.Delete;

		if (!await _confirmationPrompt
			.RequestYesNoAsync($"{action} {QuoteBuilder.Build(items.GetCount().AsString())}?")
			.ConfigureAwait(true))
		{
			return;
		}

		// The open files are closed next.
		IReadOnlyList<ExplorerItemDtoBase> deleted = await _deletion
			.DeleteManyAsync(items, Hierarchy)
			.ConfigureAwait(true);

		foreach (FolderDto parent in deleted
			.Select(static x => x.Parent)
			.OfType<FolderDto>()
			.Distinct())
		{
			_checkMarks.Refresh(parent);
		}

		UpdateHierarchySummary();

		// The deleted objects may have been the last ones shown.
		HideAllFileContentsCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Asks the view to highlight the row of an object where it shows it.
	/// </summary>
	private void Highlight(ExplorerItemDtoBase dto)
	{
		// The window may have closed while the contents were copied.
		if (IsDisposed || _nodes.FindNode(dto) is not { } node)
		{
			return;
		}

		_highlightSignal.OnNext(node);
	}

	/// <summary>
	/// Hides the decrypted contents once the auto-lock expires and refreshes the command that hides them all.
	/// </summary>
	private async Task LockAsync()
	{
		await _protectionScenarios
			.LockAsync()
			.ConfigureAwait(true);

		HideAllFileContentsCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Re-evaluates the commands that stay off while an action runs.
	/// </summary>
	private void NotifyActionCommandsCanExecuteChanged()
	{
		AddCommand.NotifyCanExecuteChanged();

		ChangePasswordCommand.NotifyCanExecuteChanged();

		CopyContentByContextMenuCommand.NotifyCanExecuteChanged();

		DecryptFolderCommand.NotifyCanExecuteChanged();

		DeleteCommand.NotifyCanExecuteChanged();

		EditFileCommand.NotifyCanExecuteChanged();

		EditNoteCommand.NotifyCanExecuteChanged();

		EncryptFolderCommand.NotifyCanExecuteChanged();

		ExecuteFileCommand.NotifyCanExecuteChanged();

		ExportCommand.NotifyCanExecuteChanged();

		ImportCommand.NotifyCanExecuteChanged();

		RenameCommand.NotifyCanExecuteChanged();

		SeedBrokenSamplesCommand.NotifyCanExecuteChanged();

		SeedLargeSamplesCommand.NotifyCanExecuteChanged();

		SeedSamplesCommand.NotifyCanExecuteChanged();

		SetCheckAllCommand.NotifyCanExecuteChanged();

		SetFavoriteCommand.NotifyCanExecuteChanged();

		SetMultipleSelectionCommand.NotifyCanExecuteChanged();

		ShowFavoritesCommand.NotifyCanExecuteChanged();

		ShowFileContentsCommand.NotifyCanExecuteChanged();

		ShowFolderContentsCommand.NotifyCanExecuteChanged();

		ShowHotkeysEditorCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Refreshes the commands of the multiple selection, and ends the mode once the tree has no object left to check.
	/// </summary>
	private void OnHierarchyCountChanged(int count)
	{
		SetCheckAllCommand.NotifyCanExecuteChanged();

		SetMultipleSelectionCommand.NotifyCanExecuteChanged();

		if (count > 0 || !IsMultipleSelection)
		{
			return;
		}

		SetMultipleSelection(false);
	}

	/// <summary>
	/// Saves a folder of the tree expanded or collapsed, unless the editor is read-only or busy with an action.
	/// </summary>
	private void SaveIsExpanded(Guid folderId, bool isExpanded)
	{
		if (IsReadOnly || IsActionInProgress)
		{
			return;
		}

		_exceptionHandler.Watch(_propertyWriter.UpdateIsExpandedAsync(folderId, isExpanded));
	}

	/// <summary>
	/// Saves an object of the tree selected or cleared, unless the editor is read-only, busy with an action or not shown.
	/// </summary>
	private void SaveIsSelected(ExplorerItemDtoBase item, bool isSelected)
	{
		if (IsReadOnly
			|| IsActionInProgress
			|| !IsWindowShown)
		{
			return;
		}

		_exceptionHandler.Watch(_propertyWriter.UpdateIsSelectedAsync(item, isSelected));
	}

	/// <summary>
	/// Adds to the tree the run of samples that <paramref name="seed" /> makes, with the menu closed, and counts the objects
	/// again.
	/// </summary>
	private async Task SeedAsync(Func<Collection<ExplorerItemDtoBase>, Task> seed)
	{
		IsLeftDrawerOpened = false;

		// The search could hide the samples.
		Search.Clear();

		await seed(Hierarchy).ConfigureAwait(true);

		UpdateHierarchySummary();
	}

	/// <summary>
	/// Marks a row selected and makes it the <see cref="SelectedNode" />.
	/// </summary>
	private void SelectNode(ExplorerNodeViewModelBase node)
	{
		node.IsSelected = true;

		SelectedNode = node;
	}

	/// <inheritdoc cref="IProtectionScenarios.ShowFileContentsAsync" />
	private async Task<bool> ShowFileContentsCoreAsync(FileDto dto)
	{
		if (!await _protectionScenarios
			.ShowFileContentsAsync(dto)
			.ConfigureAwait(true))
		{
			return false;
		}

		HideAllFileContentsCommand.NotifyCanExecuteChanged();

		return true;
	}

	/// <summary>
	/// Switches the right side sheet content.
	/// </summary>
	private void SwitchRightSideSheetContent(RightSideSheetContentKind content)
	{
		if (RightSideSheetContent == content)
		{
			IsRightSideSheetOpened = false;

			return;
		}

		_logger.LogInformation($"Show {content switch
		{
			RightSideSheetContentKind.CopyHistory => "copy history",
			RightSideSheetContentKind.ExecutingFiles => "executing files",
			_ => "unknown"
		}}");

		RightSideSheetContent = content;

		IsRightSideSheetOpened = true;
	}

	/// <summary>
	/// Unchecks every object and turns the check of every shown object off.
	/// </summary>
	private void UncheckAll()
	{
		IsCheckAll = false;

		_checkMarks.UncheckAll(Hierarchy);
	}

	/// <summary>
	/// Counts the number of objects in <see cref="ViewModelBase.Hierarchy" />.
	/// </summary>
	private void UpdateHierarchySummary() => HierarchySummary = Hierarchy.GetCount().AsString();
	#endregion
}
