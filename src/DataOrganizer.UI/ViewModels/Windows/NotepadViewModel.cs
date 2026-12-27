using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Helpers;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Extensions;
using DataOrganizer.UI.Messages.Documents;
using DynamicData;
using DynamicData.Binding;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Windows;

/// <summary>
/// View model for <c>NotepadWindow</c>.
/// </summary>
internal sealed partial class NotepadViewModel : ObservableDisposableBase
{
	#region Properties
	/// <summary>
	/// Tab Ctrl+Tab goes back to.
	/// </summary>
	[ObservableProperty]
	public partial NotepadTabViewModel? PreviousTab { get; set; }

	/// <summary>
	/// Tab that is selected.
	/// </summary>
	[ObservableProperty]
	public partial NotepadTabViewModel? SelectedTab { get; set; }

	/// <summary>
	/// Open tabs; at least one is always open.
	/// </summary>
	public ObservableCollection<NotepadTabViewModel> Tabs { get; } = [];
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="PreviousTab" /> changes.
	/// </summary>
	partial void OnPreviousTabChanged(NotepadTabViewModel? value) => _sessionState.PreviousTabFileName = value?.FileName;

	/// <summary>
	/// Called when <see cref="SelectedTab" /> changes.
	/// </summary>
	partial void OnSelectedTabChanged(NotepadTabViewModel? value)
	{
		WriteSettings();

		// A file that could not be opened is tried again each time its tab is chosen, once the tabs are read; the try waits
		// for the window to settle, as a window that opens chooses its first tab for a moment.
		if (!_isKeepingTabs || value is not { IsReadOnly: true })
		{
			return;
		}

		_dispatcher.Post(() => ReadAgain(value), UiPriority.Background);
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Brings the main window back from the minimized state and activates it.
	/// </summary>
	[RelayCommand]
	private void ActivateMainWindow() => _mainWindowActivator.ActivateMainWindow();

	/// <summary>
	/// Adds a tab with a new name at the end and selects it.
	/// </summary>
	[RelayCommand]
	private void AddTab()
	{
		// The name of a file that no tab shows is not free either, as the file of the new tab is written at once.
		string name = _fileNames.GetNewName([.. Tabs.Select(x => x.Name), .. _fileNames.GetNames(_fileList.FindFileNames())]);

		NotepadTabViewModel tab = new(_documentTextFactory.Create(), _fileNames.GetFileName(name), name);

		Tabs.Add(tab);

		SelectedTab = tab;

		// The texts are kept on the disk once they have been read from it.
		if (!_isKeepingTabs)
		{
			return;
		}

		_texts.Follow(tab);
	}

	/// <summary>
	/// Brings the main window to the center of the screen of the notepad.
	/// </summary>
	[RelayCommand]
	private void CenterMainWindow() => _mainWindowActivator.CenterMainWindow();

	/// <summary>
	/// Closes a tab, after a question when it has text; the last one gives way to a new tab.
	/// </summary>
	[RelayCommand]
	private async Task CloseTabAsync(NotepadTabViewModel? tab)
	{
		if (tab is null)
		{
			return;
		}

		if (HasText(tab) && !await _confirmationPrompt
			.RequestYesNoAsync(
				$"{Strings.Close} {QuoteBuilder.Build(tab.Name)}?",
				DialogHostIdentifiers.Notepad)
			.ConfigureAwait(true))
		{
			return;
		}

		RemoveTab(tab);
	}

	/// <summary>
	/// Closes a group of tabs at once, after one question when any of them has text; a refusal closes none of them.
	/// </summary>
	[RelayCommand]
	private async Task CloseTabsAsync(IEnumerable? items)
	{
		if (items is null)
		{
			return;
		}

		// The selected tab goes last, so the others close without being shown on the way.
		NotepadTabViewModel[] tabs = [.. items
			.OfType<NotepadTabViewModel>()
			.OrderBy(x => x == SelectedTab)];

		if (tabs.Any(HasText) && !await _confirmationPrompt
			.RequestYesNoAsync(
				Strings.CloseTabsTextWillBeDeleted,
				DialogHostIdentifiers.Notepad)
			.ConfigureAwait(true))
		{
			return;
		}

		foreach (NotepadTabViewModel tab in tabs)
		{
			RemoveTab(tab);
		}
	}

	/// <summary>
	/// Shows the folder of the texts of the tabs in the file manager, in a window of it that is already open if there is
	/// one.
	/// </summary>
	[RelayCommand]
	private void OpenFolder() => _directoryAccessor.OpenDirectory(_appEnvironment.NotepadDirectoryPath);

	/// <summary>
	/// Gives a tab and the file of its text the name entered in a dialog of the notepad, which accepts only a name that
	/// is free and fits a file.
	/// </summary>
	[RelayCommand]
	private async Task RenameTabAsync(NotepadTabViewModel? tab)
	{
		if (tab is null)
		{
			return;
		}

		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			DialogHostIdentifier = DialogHostIdentifiers.Notepad,
			Header = ObjectHeaderBuilder.Build(Strings.Rename, tab.Name),
			Key = tab.Name,
			KeyHint = Strings.Name,
			KeyValidator = x => _fileNames.FindNameError(x, Tabs.Where(y => y != tab).Select(y => y.Name))
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		_texts.Rename(tab, result.Key);

		// The renamed tab may be the way back of Ctrl+Tab, which the session keeps by the name of its file.
		_sessionState.PreviousTabFileName = PreviousTab?.FileName;
	}

	/// <summary>
	/// Shows the content search of the main window with the text selected in the shown tab.
	/// </summary>
	[RelayCommand]
	private void ShowContentSearch()
	{
		_messenger.Send(new ShowContentSearchMessage(_messenger.RequestSelectedText(SelectedTextSource.Notepad)?.Text));
	}
	#endregion

	#region Data
	/// <inheritdoc cref="IAppEnvironment" />
	private readonly IAppEnvironment _appEnvironment;

	/// <inheritdoc cref="IConfirmationPrompt" />
	private readonly IConfirmationPrompt _confirmationPrompt;

	/// <inheritdoc cref="IDirectoryAccessor" />
	private readonly IDirectoryAccessor _directoryAccessor;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="IDocumentTextFactory" />
	private readonly IDocumentTextFactory _documentTextFactory;

	/// <inheritdoc cref="IDocumentEncodingSwitcher" />
	private readonly IDocumentEncodingSwitcher _encodingSwitcher;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="INotepadFileList" />
	private readonly INotepadFileList _fileList;

	/// <inheritdoc cref="INotepadFileNames" />
	private readonly INotepadFileNames _fileNames;

	/// <inheritdoc cref="IMainWindowActivator" />
	private readonly IMainWindowActivator _mainWindowActivator;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INotepadSessionState" />
	private readonly INotepadSessionState _sessionState;

	/// <inheritdoc cref="INotepadSettingsStore" />
	private readonly INotepadSettingsStore _settingsStore;

	/// <inheritdoc cref="ISyntaxRegistry" />
	private readonly ISyntaxRegistry _syntaxRegistry;

	/// <inheritdoc cref="ITextInputPrompt" />
	private readonly ITextInputPrompt _textInputPrompt;

	/// <inheritdoc cref="INotepadTexts" />
	private readonly INotepadTexts _texts;

	/// <summary>
	/// <c>True</c> once the tabs have been read from the disk and until the notepad closes: meanwhile the tabs and their
	/// texts are written back, and a closed tab takes its text away.
	/// </summary>
	private bool _isKeepingTabs;
	#endregion

	#region Constructors
	/// <summary>
	/// Opens the first tab and writes the tabs on each change; a new encoding of a tab reads its text again.
	/// </summary>
	public NotepadViewModel(
		IAppEnvironment appEnvironment,
		IConfirmationPrompt confirmationPrompt,
		IDirectoryAccessor directoryAccessor,
		IDispatcherAccessor dispatcher,
		IDocumentEncodingSwitcher encodingSwitcher,
		IDocumentTextFactory documentTextFactory,
		IMainWindowActivator mainWindowActivator,
		IMessenger messenger,
		INotepadFileList fileList,
		INotepadFileNames fileNames,
		INotepadSessionState sessionState,
		INotepadSettingsStore settingsStore,
		INotepadTexts texts,
		ISyntaxRegistry syntaxRegistry,
		ITaskExceptionHandler exceptionHandler,
		ITextInputPrompt textInputPrompt)
	{
		_appEnvironment = appEnvironment;

		_confirmationPrompt = confirmationPrompt;

		_directoryAccessor = directoryAccessor;

		_dispatcher = dispatcher;

		_documentTextFactory = documentTextFactory;

		_encodingSwitcher = encodingSwitcher;

		_exceptionHandler = exceptionHandler;

		_fileList = fileList;

		_fileNames = fileNames;

		_mainWindowActivator = mainWindowActivator;

		_messenger = messenger;

		_sessionState = sessionState;

		_settingsStore = settingsStore;

		_syntaxRegistry = syntaxRegistry;

		_textInputPrompt = textInputPrompt;

		_texts = texts;

		// A tab opened, closed or moved, or a change of any property of a tab or of its editor, writes the tabs.
		Tabs
			.ToObservableChangeSet()
			.AutoRefresh()
			.AutoRefreshOnObservable(x => x.Editor.WhenAnyPropertyChanged())
			.Subscribe(_ => WriteSettings())
			.DisposeWith(_disposables);

		// A choice of another encoding reads the text of its tab again.
		Tabs
			.ToObservableChangeSet()
			.SubscribeMany(x => x.Editor
				.WhenValueChanged(y => y.Encoding, notifyOnInitialValue: false)
				.Subscribe(y => _exceptionHandler.Watch(ChangeEncodingAsync(x, y))))
			.Subscribe()
			.DisposeWith(_disposables);

		AddTab();
	}
	#endregion

	#region Methods
	/// <summary>
	/// Opens a tab for each text on the disk, in the order and with the state their settings keep, and reads the texts;
	/// without texts the open tabs stay and get their files. From then on every change of the tabs and their texts is
	/// written back, and a closed tab takes its text away.
	/// </summary>
	public void LoadTabs()
	{
		NotepadViewSettings? settings = _settingsStore.Read();

		NotepadTabSettings[] files = NotepadSettingsMapper.Arrange(
			_fileList.FindFileNames(),
			settings?.Tabs);

		if (files.Length > 0)
		{
			RestoreTabs(files, settings?.SelectedTabFileName);

			foreach (NotepadTabViewModel tab in Tabs)
			{
				_texts.Load(tab);
			}
		}
		else
		{
			foreach (NotepadTabViewModel tab in Tabs)
			{
				_texts.Follow(tab);
			}
		}

		// Reading the tabs changes nothing to write, so the writes start once they are read.
		_isKeepingTabs = true;
	}

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		// No pause in typing comes after the close, so a text still waiting for one is written now.
		_texts.WritePending();

		// Once more as the window closes, in case a write after a change failed.
		WriteSettings();

		// The window may still change the selected tab as it goes, after the last write.
		_isKeepingTabs = false;

		base.AfterDispose();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// <c>True</c> when the text of the tab has more than white space.
	/// </summary>
	private static bool HasText(NotepadTabViewModel tab) => !string.IsNullOrWhiteSpace(tab.Editor.Document.Text);

	/// <summary>
	/// Reads the text of a tab again from the same bytes in the encoding chosen for it; a change of the encoding writes the
	/// settings, so they name it before any text is written in it.
	/// </summary>
	private Task<bool> ChangeEncodingAsync(NotepadTabViewModel tab, string? encoding)
	{
		return _encodingSwitcher.SwitchAsync(
			tab.Editor,
			encoding,
			SnackbarHostIdentifiers.Notepad,
			$"notepad tab {tab.FileName}");
	}

	/// <summary>
	/// Stops writing the text of a closed tab and erases it from the disk once the texts are kept there.
	/// </summary>
	private void EraseText(NotepadTabViewModel tab)
	{
		_texts.Forget(tab);

		if (!_isKeepingTabs)
		{
			return;
		}

		_texts.Erase(tab);
	}

	/// <summary>
	/// Returns the open tab of a file named in the settings or the session; <c>null</c> when none is open.
	/// </summary>
	private NotepadTabViewModel? FindTab(string? fileName)
	{
		string? openFileName = NotepadSettingsMapper.FindFileName([.. Tabs.Select(x => x.FileName)], fileName);

		return Tabs.FirstOrDefault(x => x.FileName == openFileName);
	}

	/// <summary>
	/// Reads the file of a chosen tab again while the tab is still chosen, the file is still unread and the tabs are kept.
	/// </summary>
	private void ReadAgain(NotepadTabViewModel tab)
	{
		if (!_isKeepingTabs || tab != SelectedTab || !tab.IsReadOnly)
		{
			return;
		}

		_texts.Load(tab);
	}

	/// <summary>
	/// Takes a tab away with its editor and its text; the last one gives way to a new tab.
	/// </summary>
	private void RemoveTab(NotepadTabViewModel tab)
	{
		Tabs.Remove(tab);

		EraseText(tab);

		// A closed tab is no way back, and its name may go to a new tab.
		if (tab == PreviousTab)
		{
			PreviousTab = null;
		}

		if (Tabs.Count > 0)
		{
			return;
		}

		AddTab();
	}

	/// <summary>
	/// Opens a tab for each file in the given order with the state kept for it, selects the saved one, or the first one
	/// when it is missing, and gives Ctrl+Tab the way back kept for the session.
	/// </summary>
	private void RestoreTabs(NotepadTabSettings[] files, string? selectedFileName)
	{
		string[] names = _fileNames.GetNames([.. files.Select(x => x.FileName)]);

		Tabs.Clear();

		for (int i = 0; i < files.Length; i++)
		{
			Tabs.Add(NotepadSettingsMapper.CreateTab(
				files[i].FileName,
				names[i],
				files[i],
				_documentTextFactory.Create(),
				_syntaxRegistry));
		}

		SelectedTab = FindTab(selectedFileName) ?? Tabs[0];

		PreviousTab = FindTab(_sessionState.PreviousTabFileName);
	}

	/// <summary>
	/// Writes the settings of the tabs to the disk while the notepad keeps its tabs there.
	/// </summary>
	private void WriteSettings()
	{
		if (!_isKeepingTabs)
		{
			return;
		}

		_settingsStore.Write(NotepadSettingsMapper.Create(Tabs, SelectedTab));
	}
	#endregion
}
