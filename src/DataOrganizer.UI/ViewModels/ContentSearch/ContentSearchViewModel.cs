using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Messages;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Messages;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Extensions;
using DataOrganizer.UI.Helpers;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.Workflows.HierarchyScenarios.Messages;
using DynamicData.Binding;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the panel that searches the contents of the files and the datasets and the notes.
/// </summary>
internal sealed partial class ContentSearchViewModel :
	ObservableDisposableBase,
	IRecipient<DatasetValuesHiddenMessage>,
	IRecipient<FileContentsEditedMessage>,
	IRecipient<NoteEditedMessage>,
	IRecipient<ObjectDeletedMessage>,
	IRecipient<ShowProgressBarMessage>
{
	#region Properties
	/// <summary>
	/// Asks the search box to take the keyboard focus with its text selected.
	/// </summary>
	public IObservable<Unit> FocusSignal => _focusSignal;

	/// <inheritdoc cref="ContentSearchViewSettings.Height" />
	[ObservableProperty]
	public partial double Height { get; set; }

	/// <summary>
	/// <c>True</c> while an action such as an encryption or an import keeps the search off.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SearchCommand))]
	[NotifyCanExecuteChangedFor(nameof(SearchOrStopCommand))]
	public partial bool IsActionInProgress { get; private set; }

	/// <summary>
	/// <c>True</c> while the panel is shown.
	/// </summary>
	[ObservableProperty]
	public partial bool IsOpen { get; private set; }

	/// <summary>
	/// <c>True</c> while a search runs.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SearchOrStopCommand))]
	[NotifyCanExecuteChangedFor(nameof(ToggleDatasetsCommand))]
	[NotifyCanExecuteChangedFor(nameof(ToggleFilesCommand))]
	[NotifyCanExecuteChangedFor(nameof(ToggleMatchCaseCommand))]
	[NotifyCanExecuteChangedFor(nameof(ToggleNotesCommand))]
	[NotifyCanExecuteChangedFor(nameof(ToggleWholeWordCommand))]
	public partial bool IsSearching { get; private set; }

	/// <inheritdoc cref="ContentSearchViewSettings.MatchCase" />
	[ObservableProperty]
	public partial bool MatchCase { get; set; }

	/// <inheritdoc cref="RecordMatchCommandsViewModel" />
	public RecordMatchCommandsViewModel RecordCommands { get; }

	/// <inheritdoc cref="ContentSearchResultsViewModel" />
	public ContentSearchResultsViewModel Results { get; }

	/// <inheritdoc cref="ContentSearchViewSettings.SearchDatasets" />
	[ObservableProperty]
	public partial bool SearchDatasets { get; set; }

	/// <inheritdoc cref="ContentSearchViewSettings.SearchFiles" />
	[ObservableProperty]
	public partial bool SearchFiles { get; set; }

	/// <inheritdoc cref="ContentSearchViewSettings.SearchNotes" />
	[ObservableProperty]
	public partial bool SearchNotes { get; set; }

	/// <summary>
	/// Text typed into the search box.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SearchCommand))]
	[NotifyCanExecuteChangedFor(nameof(SearchOrStopCommand))]
	public partial string? Text { get; set; }

	/// <inheritdoc cref="ContentSearchViewSettings.WholeWord" />
	[ObservableProperty]
	public partial bool WholeWord { get; set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="IsActionInProgress" /> changes.
	/// </summary>
	partial void OnIsActionInProgressChanged(bool value)
	{
		RecordCommands.IsActionInProgress = value;

		if (!value)
		{
			return;
		}

		Stop();
	}

	/// <summary>
	/// Called when <see cref="IsOpen" /> changes.
	/// </summary>
	partial void OnIsOpenChanged(bool value)
	{
		RecordCommands.IsPanelOpen = value;

		if (value)
		{
			return;
		}

		Stop();

		Results.HideOpenedValues();
	}

	/// <summary>
	/// Called when <see cref="Text" /> changes.
	/// </summary>
	partial void OnTextChanged(string? value)
	{
		// The text is no longer the one taken from the file.
		FollowTextFile(null);
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Forgets the results and moves the focus to the search box, as the button of the command turns off under it.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanClearResults))]
	private void ClearResults()
	{
		ForgetResults();

		_focusSignal.OnNext(Unit.Default);
	}

	/// <summary>
	/// Hides the panel.
	/// </summary>
	[RelayCommand]
	private void Hide() => IsOpen = false;

	/// <summary>
	/// Opens a match in its file or its note; the row of an object opens nothing.
	/// </summary>
	[RelayCommand]
	private void OpenMatch(ContentSearchRowViewModelBase? row)
	{
		if (row is not MatchRowViewModelBase match || Results.Query is not { } query)
		{
			return;
		}

		if (IsActionInProgress)
		{
			_notification.ShowWarningSnackbar(Strings.AnotherOperationInProgress);

			return;
		}

		match.Open(_matchOpener, query);
	}

	/// <summary>
	/// Searches the chosen scopes of the checked objects, or of all of them without checks, for <see cref="Text" /> in place of
	/// the running search.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanSearch))]
	private async Task SearchAsync()
	{
		if (Text is not { Length: > 0 } text)
		{
			return;
		}

		_logger.LogInformation("Search the contents of files");

		ContentSearchRequest request = new()
		{
			Objects = GetObjectsToSearch(),
			Query = new()
			{
				MatchCase = MatchCase,
				Text = text,
				WholeWord = WholeWord
			},
			Scopes = GetScopes()
		};

		_searchedScopes = request.Scopes;

		Results.Begin(request.Query);

		IsSearching = true;

		await _runner
			.RunAsync(request, Apply)
			.ConfigureAwait(true);
	}

	/// <summary>
	/// Stops the running search or starts one.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanSearchOrStop))]
	private Task SearchOrStopAsync()
	{
		if (!IsSearching)
		{
			return SearchAsync();
		}

		Stop();

		return Task.CompletedTask;
	}

	/// <summary>
	/// Shows the panel, takes over the text selected in the editor and moves the focus to the search box.
	/// </summary>
	[RelayCommand]
	private void Show()
	{
		SelectedText? selected = _messenger.RequestSelectedText(SelectedTextSource.Editor);

		ShowWithText(selected?.Text);

		if (selected is null)
		{
			return;
		}

		FollowTextFile(selected.FileId);
	}

	/// <summary>
	/// Shows the hidden panel and hides the shown one.
	/// </summary>
	[RelayCommand]
	private void Toggle()
	{
		if (IsOpen)
		{
			Hide();
		}
		else
		{
			Show();
		}
	}

	/// <summary>
	/// Turns <see cref="SearchDatasets" /> on and off.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanChangeParameters))]
	private void ToggleDatasets()
	{
		if (KeepsLastScope(ContentSearchScopes.Datasets, nameof(SearchDatasets)))
		{
			return;
		}

		SearchDatasets = !SearchDatasets;
	}

	/// <summary>
	/// Turns <see cref="SearchFiles" /> on and off.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanChangeParameters))]
	private void ToggleFiles()
	{
		if (KeepsLastScope(ContentSearchScopes.Files, nameof(SearchFiles)))
		{
			return;
		}

		SearchFiles = !SearchFiles;
	}

	/// <summary>
	/// Turns <see cref="MatchCase" /> on and off.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanChangeParameters))]
	private void ToggleMatchCase() => MatchCase = !MatchCase;

	/// <summary>
	/// Turns <see cref="SearchNotes" /> on and off.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanChangeParameters))]
	private void ToggleNotes()
	{
		if (KeepsLastScope(ContentSearchScopes.Notes, nameof(SearchNotes)))
		{
			return;
		}

		SearchNotes = !SearchNotes;
	}

	/// <summary>
	/// Turns <see cref="WholeWord" /> on and off.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanChangeParameters))]
	private void ToggleWholeWord() => WholeWord = !WholeWord;
	#endregion

	#region Data
	/// <summary>
	/// Height of the panel that was never opened.
	/// </summary>
	private const double DefaultHeight = 240.0;

	/// <inheritdoc cref="ICheckMarks" />
	private readonly ICheckMarks _checkMarks;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="FocusSignal" />
	private readonly Subject<Unit> _focusSignal = new();

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMatchOpener" />
	private readonly IMatchOpener _matchOpener;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IContentSearchRunner" />
	private readonly IContentSearchRunner _runner;

	/// <inheritdoc cref="ISessionHierarchy" />
	private readonly ISessionHierarchy _sessionHierarchy;

	/// <summary>
	/// Subscription to the encryption status of <see cref="_textFile" />.
	/// </summary>
	private readonly SerialDisposable _textFileStatus = new();

	/// <inheritdoc cref="IWindowSettingsStore" />
	private readonly IWindowSettingsStore _windowSettings;

	/// <summary>
	/// Number of actions in progress; they can nest.
	/// </summary>
	private int _actionsInProgress;

	/// <summary>
	/// What the last search looks into.
	/// </summary>
	private ContentSearchScopes _searchedScopes;

	/// <summary>
	/// File that <see cref="Text" /> was selected in; <c>null</c> once the text is another one.
	/// </summary>
	private FileDto? _textFile;
	#endregion

	#region Constructors
	/// <summary>
	/// Reads the settings kept from the last start; a height that is missing or cannot size a view is the default one, and
	/// without a chosen scope the files are searched.
	/// </summary>
	public ContentSearchViewModel(
		ICheckMarks checkMarks,
		IClipboardTextWriter clipboardWriter,
		IContentSearchRunner runner,
		IDispatcherAccessor dispatcher,
		IHiddenValueReader hiddenValueReader,
		ILogger logger,
		IMatchOpener matchOpener,
		IMessenger messenger,
		INotificationService notification,
		IProcessLauncher processLauncher,
		ISessionHierarchy sessionHierarchy,
		IWindowSettingsStore windowSettings)
	{
		_checkMarks = checkMarks;

		_dispatcher = dispatcher;

		_logger = logger;

		_matchOpener = matchOpener;

		_messenger = messenger;

		_notification = notification;

		_runner = runner;

		_sessionHierarchy = sessionHierarchy;

		_windowSettings = windowSettings;

		ContentSearchViewSettings settings = windowSettings.Read<ContentSearchViewSettings>() ?? new();

		Height = ViewLengthHelper.IsUsable(settings.Height)
			? settings.Height
			: DefaultHeight;

		MatchCase = settings.MatchCase;

		SearchDatasets = settings.SearchDatasets;

		SearchNotes = settings.SearchNotes;

		SearchFiles = settings.SearchFiles || !(SearchDatasets || SearchNotes);

		WholeWord = settings.WholeWord;

		Results = new ContentSearchResultsViewModel(dispatcher, messenger);

		RecordCommands = new RecordMatchCommandsViewModel(
			Results,
			clipboardWriter,
			hiddenValueReader,
			logger,
			notification,
			processLauncher);

		Results
			.WhenPropertyChanged(static x => x.HasSearch, notifyOnInitialValue: false)
			.Subscribe(_ => ClearResultsCommand.NotifyCanExecuteChanged())
			.DisposeWith(_disposables);

		_disposables.Add(_focusSignal);

		_disposables.Add(RecordCommands);

		_disposables.Add(_textFileStatus);

		messenger.RegisterAll(this);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Forgets the results, and the text of the search box if it was selected in a decrypted file, before the tree shows
	/// other objects.
	/// </summary>
	public void Clear()
	{
		ForgetResults();

		ForgetDecryptedText();
	}

	/// <inheritdoc />
	public void Receive(DatasetValuesHiddenMessage message) => Results.HideValues(message.FileId, message.Records);

	/// <inheritdoc />
	public void Receive(FileContentsEditedMessage message) => _dispatcher.Post(() => Results.MarkChanged(message.FileId));

	/// <inheritdoc />
	public void Receive(NoteEditedMessage message)
	{
		if (!_searchedScopes.HasFlag(ContentSearchScopes.Notes))
		{
			return;
		}

		Results.MarkNoteChanged(message.ItemId);
	}

	/// <inheritdoc />
	public void Receive(ObjectDeletedMessage message)
	{
		HashSet<Guid> deletedIds = [message.Item.Id];

		if (message.Item is FolderDto folder)
		{
			deletedIds.UnionWith(folder.GetAllChildren().Select(static x => x.Id));
		}

		Results.RemoveDeleted(deletedIds);

		if (_textFile is null || !deletedIds.Contains(_textFile.Id))
		{
			return;
		}

		ForgetDecryptedText();
	}

	/// <inheritdoc />
	public void Receive(ShowProgressBarMessage message)
	{
		_ = Interlocked.Add(ref _actionsInProgress, message.IsVisible ? 1 : -1);

		// An action reports from any thread; one that has ended by the time the UI thread comes to it stops no search.
		_dispatcher.Post(() => IsActionInProgress = Volatile.Read(ref _actionsInProgress) > 0);
	}

	/// <summary>
	/// Shows the panel and moves the focus to the search box with <paramref name="text" /> in it; <c>null</c> keeps the text
	/// of the box.
	/// </summary>
	public void ShowWithText(string? text)
	{
		IsOpen = true;

		if (text is not null)
		{
			Text = text;

			// The box may hold the same text already, taken from a file.
			FollowTextFile(null);
		}

		_focusSignal.OnNext(Unit.Default);
	}

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		base.AfterDispose();

		if (MessengerSubscriptions.FormatUnsubscriptionLog(this) is { } logLine)
		{
			_logger.LogDebug(logLine);
		}

		_messenger.UnregisterAll(this);

		Stop();

		Results.Dispose();

		SaveSettings();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Shows a portion of the results; the last one ends the search.
	/// </summary>
	private void Apply(ContentSearchReport report)
	{
		Results.Add(report);

		IsSearching = report.State == ContentSearchState.Running;
	}

	/// <summary>
	/// Validates the commands of the parameters and of the scopes: those of a running search stay as they are.
	/// </summary>
	private bool CanChangeParameters() => !IsSearching;

	/// <summary>
	/// Validates <see cref="ClearResultsCommand" />.
	/// </summary>
	private bool CanClearResults() => Results.HasSearch;

	/// <summary>
	/// Validates <see cref="SearchCommand" />.
	/// </summary>
	private bool CanSearch() => !IsActionInProgress && !string.IsNullOrEmpty(Text);

	/// <summary>
	/// Validates <see cref="SearchOrStopCommand" />.
	/// </summary>
	private bool CanSearchOrStop() => IsSearching || CanSearch();

	/// <summary>
	/// Follows the file that <see cref="Text" /> was selected in: once its contents are hidden, the text leaves the search
	/// box.
	/// </summary>
	private void FollowTextFile(Guid? fileId)
	{
		_textFile = fileId is { } id
			? _sessionHierarchy
				.Hierarchy
				.FindFileBy(x => x.Id == id)
			: null;

		_textFileStatus.Disposable = _textFile?
			.WhenPropertyChanged(static x => x.EncryptionStatus, notifyOnInitialValue: false)
			.Where(static x => x.Value == EncryptionStatus.Encrypted)
			.Subscribe(_ => Text = null);
	}

	/// <summary>
	/// Empties the search box when its text was selected in a decrypted file: the status of a file that leaves the tree
	/// changes no more.
	/// </summary>
	private void ForgetDecryptedText()
	{
		if (_textFile?.EncryptionStatus != EncryptionStatus.Decrypted)
		{
			return;
		}

		Text = null;
	}

	/// <summary>
	/// Stops the running search and empties the list.
	/// </summary>
	private void ForgetResults()
	{
		Stop();

		Results.Clear();
	}

	/// <summary>
	/// Returns the objects to search in the order of the tree.
	/// </summary>
	private ExplorerItemDtoBase[] GetObjectsToSearch()
	{
		IReadOnlyList<ExplorerItemDtoBase> hierarchy = _sessionHierarchy.Hierarchy;

		IReadOnlyList<ExplorerItemDtoBase> checkedObjects = _checkMarks.GetTopmostChecked(hierarchy);

		return
		[
			.. (checkedObjects.Count > 0 ? checkedObjects : hierarchy)
				.FlattenInOrder()
		];
	}

	/// <summary>
	/// Returns what the chips choose to look into.
	/// </summary>
	private ContentSearchScopes GetScopes()
	{
		return (SearchDatasets ? ContentSearchScopes.Datasets : ContentSearchScopes.None)
			| (SearchFiles ? ContentSearchScopes.Files : ContentSearchScopes.None)
			| (SearchNotes ? ContentSearchScopes.Notes : ContentSearchScopes.None);
	}

	/// <summary>
	/// Whether <paramref name="scope" /> is the last chosen one, which has to stay on.
	/// </summary>
	private bool KeepsLastScope(ContentSearchScopes scope, string propertyName)
	{
		if (GetScopes() != scope)
		{
			return false;
		}

		// The click has turned the chip off by itself, and only a new event turns it on again.
		OnPropertyChanged(propertyName);

		return true;
	}

	/// <summary>
	/// Writes the settings of the panel; a failure only reaches the log, as the window is closing.
	/// </summary>
	private void SaveSettings()
	{
		try
		{
			_windowSettings.Write(new ContentSearchViewSettings
			{
				Height = Height,
				MatchCase = MatchCase,
				SearchDatasets = SearchDatasets,
				SearchFiles = SearchFiles,
				SearchNotes = SearchNotes,
				WholeWord = WholeWord
			});
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}

	/// <summary>
	/// Stops the running search and keeps what it has found.
	/// </summary>
	private void Stop()
	{
		if (!IsSearching)
		{
			return;
		}

		_runner.Cancel();

		IsSearching = false;

		Results.Cancel();
	}
	#endregion
}
