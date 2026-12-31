using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Helpers;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.Dto;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// View model for <c>DatasetEditorView</c>.
/// </summary>
internal sealed partial class DatasetEditorViewModel : EmbeddedEditorViewModelBase, IRecipient<DatasetRecordsMessage>
{
	#region Properties
	/// <summary>
	/// Records to highlight where the view shows them.
	/// </summary>
	public IObservable<DatasetRecordBase> HighlightSignal => _highlightSignal;

	/// <summary>
	/// The records of the dataset being edited.
	/// </summary>
	public ObservableCollection<DatasetRecordBase> Records { get; } = [];

	/// <summary>
	/// Records to scroll the view to.
	/// </summary>
	public IObservable<DatasetRecordBase> ScrollToRecordSignal => _scrollToRecordSignal;

	/// <summary>
	/// The record the user pressed or added last; <c>null</c> before the first one and once it is deleted.
	/// </summary>
	[ObservableProperty]
	public partial DatasetRecordBase? SelectedRecord { get; set; }

	/// <summary>
	/// Records for the view to show in the middle of the list, some with their notes.
	/// </summary>
	public IObservable<ShownRecord> ShowRecordSignal => _showRecordSignal;

	/// <summary>
	/// The record at the top of the list and how far the list is scrolled into it.
	/// </summary>
	[ObservableProperty]
	public partial DatasetEditorState? ViewState { get; set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="ViewState" /> changes.
	/// </summary>
	partial void OnViewStateChanged(DatasetEditorState? value)
	{
		// The state read with the records is not a change, and the view may still report its state for a moment after
		// the file has been closed.
		if (value is not { } state || !CanSaveEditorState)
		{
			return;
		}

		SaveEditorState(state);
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Reads the records and the stored view state once.
	/// </summary>
	[RelayCommand]
	internal async Task ContainerLoadedAsync()
	{
		if (IsInitialized)
		{
			return;
		}

		if (!await LoadAsync().ConfigureAwait(true))
		{
			return;
		}

		_logger.LogInformation($@"Content is initialized in ""{GetType().Name}""");
	}

	/// <summary>
	/// Handles when the user has manually changed <see cref="ValueRecordBase.IsHidden" />.
	/// </summary>
	[RelayCommand]
	internal Task IsHiddenChangedAsync()
	{
		// The command does not know the record nor its new state, and who listens compares the values.
		NotifyValuesHidden();

		// Do not check "IsReadOnly" in "CanExecute", otherwise "ToggleButton" will not be enabled.
		if (IsReadOnly)
		{
			return Task.CompletedTask;
		}

		_logger.LogInformation($"{nameof(ValueRecordBase.IsHidden)} property of record is changed");

		return SaveContentsAsync(FileContentsChange.View);
	}

	/// <summary>
	/// Moves a dragged record to the place it is dropped at and saves the records.
	/// </summary>
	[RelayCommand]
	internal Task MoveRecordAsync(DatasetRecordMove? move)
	{
		// The drop target runs the command without asking "CanExecute", so the rule is checked here.
		if (move is null || !IsEditingEnabled)
		{
			return Task.CompletedTask;
		}

		if (!DatasetRecordTree.Move(
			Records,
			move.Record,
			move.Target,
			move.Index))
		{
			return Task.CompletedTask;
		}

		_logger.LogInformation("Records reordered by drag-and-drop");

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <summary>
	/// Adds a <see cref="RecordsGroup" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task AddGroupAsync(RecordsGroup? group)
	{
		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = GetAddHeader(
				Strings.AddGroupTo,
				Strings.AddGroupToGroup,
				group),
			IsSensitive = IsEncrypted,
			KeyHint = Strings.Name,
			SecondaryConfirmText = Strings.SaveAndShow
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await AddGroupCoreAsync(
			result.Key,
			group,
			result.IsSecondaryConfirmed).ConfigureAwait(false);
	}

	/// <summary>
	/// Adds a <see cref="KeyValueRecord" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task AddKeyValueAsync(RecordsGroup? group)
	{
		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = GetAddHeader(
				Strings.AddKeyAndValueTo,
				Strings.AddKeyAndValueToGroup,
				group),
			IsSensitive = IsEncrypted,
			KeyHint = Strings.Key,
			MaskValueInput = IsEncrypted,
			SecondaryConfirmText = Strings.SaveAndShow,
			ValueHint = Strings.Value
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await AddKeyValueCoreAsync(
			result.Key,
			result.Value,
			group,
			result.IsSecondaryConfirmed).ConfigureAwait(false);
	}

	/// <summary>
	/// Adds a <see cref="ValueRecord" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task AddValueAsync(RecordsGroup? group)
	{
		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = GetAddHeader(
				Strings.AddValueTo,
				Strings.AddValueToGroup,
				group),
			IsSensitive = IsEncrypted,
			KeyHint = Strings.Value,
			MaskKeyInput = IsEncrypted,
			SecondaryConfirmText = Strings.SaveAndShow
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await AddValueCoreAsync(
			result.Key,
			group,
			result.IsSecondaryConfirmed).ConfigureAwait(false);
	}

	/// <summary>
	/// Collapses all <see cref="RecordsGroup" /> in <see cref="RecordsGroup" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasGroups))]
	private Task CollapseAsync(RecordsGroup? group) => ExpandCollapseCoreAsync(group, false);

	/// <summary>
	/// Copies <see cref="KeyValueRecord" /> key and value to system clipboard.
	/// </summary>
	[RelayCommand]
	private async Task CopyKeyValueToClipboardAsync(KeyValueRecord? record)
	{
		if (record is null)
		{
			return;
		}

		if (!await _clipboardWriter
			.WriteTextAsync(KeyValueText.Compose(record.Key, record.Value), isSensitive: IsEncrypted)
			.ConfigureAwait(true))
		{
			return;
		}

		// The dataset may have closed while the text was written.
		if (IsDisposed)
		{
			return;
		}

		_highlightSignal.OnNext(record);
	}

	/// <summary>
	/// Deletes a <see cref="RecordsGroup" /> from <see cref="Records" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private Task DeleteGroupAsync(RecordsGroup? group)
	{
		if (group is null)
		{
			return Task.CompletedTask;
		}

		return DeleteRecordAsync(group, DatasetRecordNames.GetShownName(group));
	}

	/// <summary>
	/// Deletes a <see cref="KeyValueRecord" /> from <see cref="Records" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private Task DeleteKeyValueRecordAsync(KeyValueRecord? record)
	{
		if (record is null)
		{
			return Task.CompletedTask;
		}

		return DeleteRecordAsync(record, DatasetRecordNames.GetShownName(record));
	}

	/// <summary>
	/// Deletes a <see cref="ValueRecord" /> from <see cref="Records" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private Task DeleteValueRecordAsync(ValueRecord? record)
	{
		if (record is null)
		{
			return Task.CompletedTask;
		}

		return DeleteRecordAsync(record, DatasetRecordNames.GetShownName(record));
	}

	/// <summary>
	/// Edits a <see cref="KeyValueRecord" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task EditKeyValueAsync(KeyValueRecord? record)
	{
		if (record is null)
		{
			return;
		}

		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = BuildRecordHeader(Strings.Edit, record),
			IsSensitive = IsEncrypted,
			Key = record.Key,
			KeyHint = Strings.Key,
			MaskValueInput = record.IsHidden,
			Value = record.Value,
			ValueHint = Strings.Value
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await EditKeyValueCoreAsync(
			record,
			result.Key,
			result.Value).ConfigureAwait(false);
	}

	/// <summary>
	/// Edits <see cref="DatasetRecordBase.Note" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task EditNoteAsync(DatasetRecordBase? record)
	{
		if (record is null)
		{
			return;
		}

		TextInputResult result = await _textInputPrompt.RequestMultilineTextAsync(
			record.Note,
			DatasetRecordNames.GetShownName(record),
			isSensitive: IsEncrypted)
			.ConfigureAwait(true);

		if (!result.IsConfirmed)
		{
			return;
		}

		await EditNoteCoreAsync(record, result.Value).ConfigureAwait(false);
	}

	/// <summary>
	/// Edits a <see cref="ValueRecord" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task EditValueAsync(ValueRecord? record)
	{
		if (record is null)
		{
			return;
		}

		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = BuildRecordHeader(Strings.Edit, record),
			IsSensitive = IsEncrypted,
			Key = record.Value,
			KeyHint = Strings.Value,
			MaskKeyInput = record.IsHidden
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await EditValueCoreAsync(record, result.Key).ConfigureAwait(false);
	}

	/// <summary>
	/// Expands all <see cref="RecordsGroup" /> in <see cref="RecordsGroup" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasGroups))]
	private Task ExpandAsync(RecordsGroup? group) => ExpandCollapseCoreAsync(group, true);

	/// <summary>
	/// Expands or collapses all <see cref="RecordsGroup" /> in <see cref="Records" /> depending on <paramref name="expand"/> value.
	/// </summary>
	[RelayCommand]
	private Task ExpandCollapseAsync(bool expand) => ExpandCollapseCoreAsync(null, expand);

	/// <summary>
	/// Saves the records as a change of the view once the user has expanded or collapsed a group.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private Task<bool> GroupExpandedCollapsedByUserAsync() => SaveContentsAsync(FileContentsChange.View);

	/// <summary>
	/// Sets <see cref="ValueRecordBase.IsHidden" /> value to <c>True</c> to all records in <see cref="RecordsGroup" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasChildren))]
	private Task HideAsync(RecordsGroup? group) => ShowHideCoreAsync(group, true);

	/// <summary>
	/// Renames a <see cref="RecordsGroup" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(IsEditingEnabled))]
	private async Task RenameGroupAsync(RecordsGroup? group)
	{
		if (group is null)
		{
			return;
		}

		KeyValueInputParameters parameters = new()
		{
			DefaultButtonText = Strings.Save,
			Header = BuildRecordHeader(Strings.Rename, group),
			IsSensitive = IsEncrypted,
			Key = group.Name,
			KeyHint = Strings.Name
		};

		if (await _textInputPrompt
			.RequestKeyValueInputAsync(parameters)
			.ConfigureAwait(true) is not { } result)
		{
			return;
		}

		await RenameGroupCoreAsync(group, result.Key).ConfigureAwait(false);
	}

	/// <summary>
	/// Sets <see cref="ValueRecordBase.IsHidden" /> value to <c>False</c> to all records in <see cref="RecordsGroup" />.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasChildren))]
	private Task ShowAsync(RecordsGroup? group) => ShowHideCoreAsync(group, false);

	/// <summary>
	/// Sets <see cref="ValueRecordBase.IsHidden" /> value from <paramref name="hide"/> to all records in <see cref="Records" />.
	/// </summary>
	[RelayCommand]
	private Task ShowHideAsync(bool hide) => ShowHideCoreAsync(null, hide);

	/// <summary>
	/// Sorts <see cref="RecordsGroup" /> child objects in <see cref="ListSortDirection.Ascending" /> order.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasChildren))]
	private Task SortAscendingAsync(RecordsGroup? group) => ConfirmAndSortAsync(group, ListSortDirection.Ascending);

	/// <summary>
	/// Sorts <see cref="Records" /> ascending or descending order.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasRecords))]
	private Task SortAscendingDescendingAsync(ListSortDirection direction) => ConfirmAndSortAsync(null, direction);

	/// <summary>
	/// Sorts <see cref="RecordsGroup" /> child objects in <see cref="ListSortDirection.Descending" /> order.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasChildren))]
	private Task SortDescendingAsync(RecordsGroup? group) => ConfirmAndSortAsync(group, ListSortDirection.Descending);
	#endregion

	#region Data
	/// <inheritdoc cref="IClipboardTextWriter" />
	private readonly IClipboardTextWriter _clipboardWriter;

	/// <inheritdoc cref="IConfirmationPrompt" />
	private readonly IConfirmationPrompt _confirmationPrompt;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <summary>
	/// Records to highlight where the view shows them.
	/// </summary>
	private readonly Subject<DatasetRecordBase> _highlightSignal = new();

	/// <summary>
	/// Records to scroll the view to.
	/// </summary>
	private readonly Subject<DatasetRecordBase> _scrollToRecordSignal = new();

	/// <inheritdoc cref="ShowRecordSignal" />
	private readonly Subject<ShownRecord> _showRecordSignal = new();

	/// <inheritdoc cref="ITextInputPrompt" />
	private readonly ITextInputPrompt _textInputPrompt;

	/// <summary>
	/// Change of the records whose save failed; <c>null</c> while every change is saved.
	/// </summary>
	private FileContentsChange? _unsavedChange;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetEditorViewModel" /> class.
	/// </summary>
	public DatasetEditorViewModel(
		IClipboardTextWriter clipboardWriter,
		IConfirmationPrompt confirmationPrompt,
		IDbFailureReporter dbFailureReporter,
		IDispatcherAccessor dispatcher,
		IEditorStateStore editorStateStore,
		IEditorTargets editorTargets,
		IFileContentsOpener fileContentsOpener,
		IFileContentsWriter fileContentsWriter,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		IMessenger messenger,
		INotificationService notification,
		ISessionReadOnlyMode sessionReadOnlyMode,
		ITaskExceptionHandler exceptionHandler,
		ITextInputPrompt textInputPrompt) : base(
			dbFailureReporter,
			editorStateStore,
			editorTargets,
			fileContentsOpener,
			fileContentsWriter,
			jsonSerializer,
			logger,
			messenger,
			notification,
			sessionReadOnlyMode,
			exceptionHandler)
	{
		_clipboardWriter = clipboardWriter;

		_confirmationPrompt = confirmationPrompt;

		_dispatcher = dispatcher;

		_textInputPrompt = textInputPrompt;

		_disposables.Add(_highlightSignal);

		_disposables.Add(_scrollToRecordSignal);

		_disposables.Add(_showRecordSignal);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Receive(DatasetRecordsMessage message)
	{
		// The records of a dataset not loaded yet are not there, and an empty answer would hide every value found.
		if (message.FileId != FileId || !IsInitialized || IsContentUnavailable)
		{
			return;
		}

		message.Reply(Records);
	}

	/// <inheritdoc cref="AddGroupAsync" />
	internal Task AddGroupCoreAsync(
		string name,
		RecordsGroup? group,
		bool scrollToRecord = false)
	{
		_logger.LogInformation("Adding a records group");

		RecordsGroup record = new()
		{
			Name = name
		};

		return AddRecordAsync(
			record,
			group,
			scrollToRecord);
	}

	/// <inheritdoc cref="AddKeyValueAsync" />
	internal Task AddKeyValueCoreAsync(
		string key,
		string? value,
		RecordsGroup? group,
		bool scrollToRecord = false)
	{
		_logger.LogInformation("Adding a key & value record");

		KeyValueRecord record = new()
		{
			IsHidden = IsEncrypted,
			Key = key,
			Value = value
		};

		return AddRecordAsync(
			record,
			group,
			scrollToRecord);
	}

	/// <inheritdoc cref="AddValueAsync" />
	internal Task AddValueCoreAsync(
		string value,
		RecordsGroup? group,
		bool scrollToRecord = false)
	{
		_logger.LogInformation("Adding a value record");

		ValueRecord record = new()
		{
			IsHidden = IsEncrypted,
			Value = value
		};

		return AddRecordAsync(
			record,
			group,
			scrollToRecord);
	}

	/// <summary>
	/// Deletes a record from <see cref="Records" />.
	/// </summary>
	internal Task DeleteRecordAsync(DatasetRecordBase record)
	{
		_logger.LogInformation("Deleting a record");

		DatasetRecordTree.Delete(Records, record);

		// The selected record may be the deleted one or lie inside a deleted group.
		if (SelectedRecord is { } selected && DatasetRecordTree.FindTopRecord(Records, selected) is null)
		{
			SelectedRecord = null;
		}

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <inheritdoc cref="EditKeyValueAsync" />
	internal Task EditKeyValueCoreAsync(
		KeyValueRecord target,
		string key,
		string? value)
	{
		if (string.Equals(key, target.Key, StringComparison.Ordinal) && string.Equals(value, target.Value, StringComparison.Ordinal))
		{
			_logger.LogInformation("Ignoring edit of key and value record because key and value are the same");

			return Task.CompletedTask;
		}

		_logger.LogInformation("Editing a key and value record");

		target.Key = key;

		target.Value = value;

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <inheritdoc cref="EditNoteAsync(DatasetRecordBase?)" />
	internal Task EditNoteCoreAsync(DatasetRecordBase record, string? note)
	{
		// A record without a note and an empty note show the same.
		if (string.Equals(note ?? string.Empty, record.Note ?? string.Empty, StringComparison.Ordinal))
		{
			_logger.LogInformation("Ignoring edit of note because note is the same");

			return Task.CompletedTask;
		}

		_logger.LogInformation("Editing a note of a record");

		record.Note = note;

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <inheritdoc cref="EditValueAsync(ValueRecord?)" />
	internal Task EditValueCoreAsync(ValueRecord target, string value)
	{
		if (string.Equals(value, target.Value, StringComparison.Ordinal))
		{
			_logger.LogInformation("Ignoring edit of value record because value is the same");

			return Task.CompletedTask;
		}

		_logger.LogInformation("Editing a value record");

		target.Value = value;

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <summary>
	/// Expands or collapses all <see cref="RecordsGroup" /> in <see cref="RecordsGroup.Children" /> or in <see cref="Records" /> depending on <paramref name="expand"/> value.
	/// </summary>
	internal async Task ExpandCollapseCoreAsync(RecordsGroup? group, bool expand)
	{
		IEnumerable<DatasetRecordBase> source = group is not null ? [group] : Records;

		RecordsGroup[] groups = [.. DatasetRecordTree
			.Flatten(source)
			.OfType<RecordsGroup>()
			.Where(x => x.IsExpanded != expand)];

		if (groups.IsEmpty())
		{
			return;
		}

		_logger.LogInformation($"{(expand ? "Expand" : "Collapse")} all groups");

		await groups
			.ForEachAsync(x => _dispatcher.PostAsync(() => x.IsExpanded = expand, UiPriority.Background))
			.ConfigureAwait(false);

		await SaveContentsAsync(FileContentsChange.View).ConfigureAwait(false);
	}

	/// <inheritdoc cref="RenameGroupAsync" />
	internal Task RenameGroupCoreAsync(RecordsGroup group, string name)
	{
		if (string.Equals(name, group.Name, StringComparison.Ordinal))
		{
			_logger.LogInformation("Ignoring renaming of group name because name is the same");

			return Task.CompletedTask;
		}

		group.Name = name;

		_logger.LogInformation("Renaming a group");

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <summary>
	/// Sets <see cref="ValueRecordBase.IsHidden" /> value from <paramref name="hide"/> to all records in <see cref="RecordsGroup" /> or in <see cref="Records" />.
	/// </summary>
	internal Task ShowHideCoreAsync(RecordsGroup? group, bool hide)
	{
		ValueRecordBase[] records = [.. DatasetRecordTree
			.Flatten(group is not null ? group.Children : Records)
			.OfType<ValueRecordBase>()
			.Where(x => x.IsHidden != hide)];

		if (records.IsEmpty())
		{
			return Task.CompletedTask;
		}

		_logger.LogInformation($"{(hide ? "Hide" : "Show")} all records");

		records.ForEach(x => x.IsHidden = hide);

		if (hide)
		{
			NotifyValuesHidden();
		}

		return SaveContentsAsync(FileContentsChange.View);
	}

	/// <summary>
	/// Sorts <see cref="RecordsGroup" /> or <see cref="Records" /> in a required order.
	/// </summary>
	internal Task SortAsync(RecordsGroup? group, ListSortDirection direction)
	{
		_logger.LogInformation("Sort records");

		ObservableCollection<DatasetRecordBase> records = group is not null
			? group.Children
			: Records;

		if (!DatasetRecordTree.Sort(records, direction))
		{
			return Task.CompletedTask;
		}

		return SaveContentsAsync(FileContentsChange.Edit);
	}

	/// <inheritdoc />
	protected override Task<bool> FlushAsync(CancellationToken token = default)
	{
		// Each change is saved as it is made, so only a change whose save failed is left to write. Nothing to write is
		// not a failed write, so the checks stay here: a refused save answers "false".
		return IsReadOnly || IsContentUnavailable || _unsavedChange is not { } change
			? Task.FromResult(true)
			: SaveContentsAsync(change, token);
	}

	/// <inheritdoc />
	protected override async Task LoadContentsAsync(byte[] contents)
	{
		try
		{
			Records.AddRange(DatasetContents.Read(_jsonSerializer, contents));
		}
		finally
		{
			contents.ZeroMemory();
		}

		// A dataset that starts without records has no position to restore.
		if (Records.Count > 0)
		{
			// The state reaches the view through a binding, so it is set on the UI thread.
			ViewState = await ReadEditorStateAsync(new DatasetEditorState
			{
				TopRecordIndex = 0,
				WithinRecordOffset = 0.0
			}).ConfigureAwait(true);
		}
	}

	/// <inheritdoc />
	protected override bool TryShow(EditorTargetBase target)
	{
		if (target is not RecordTarget recordTarget || RecordTargetFinder.Find(Records, recordTarget) is not { } record)
		{
			return false;
		}

		bool isExpanded = DatasetRecordTree.ExpandGroupsAround(Records, record);

		SelectedRecord = record;

		TextPlace? notePlace = FindNotePlace(record, recordTarget);

		_showRecordSignal.OnNext(new(record, notePlace));

		if (isExpanded)
		{
			_exceptionHandler.Watch(SaveContentsAsync(FileContentsChange.View));
		}

		// The record may still match by another of its texts.
		return recordTarget.NoteOffset is null || notePlace is not null;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Composes the header of a dialog that acts on <paramref name="record" />: <paramref name="action" /> with the name the
	/// record shows.
	/// </summary>
	private static string BuildRecordHeader(string action, DatasetRecordBase record)
	{
		return ObjectHeaderBuilder.Build(action, DatasetRecordNames.GetShownName(record) ?? string.Empty);
	}

	/// <summary>
	/// Returns the match in the note of <paramref name="record" /> that <paramref name="target" /> asks for, the nearest to the
	/// place it was found at; <c>null</c> when the note is not asked for or holds no match any more.
	/// </summary>
	private static TextPlace? FindNotePlace(DatasetRecordBase record, RecordTarget target)
	{
		if (target is not { NoteOffset: { } offset, Query: { } query }
			|| TextQueryFinder.FindNearest(record.Note ?? string.Empty, query, offset) is not { } start)
		{
			return null;
		}

		return new(start, query.Text.Length);
	}

	/// <summary>
	/// <c>True</c> when <see cref="RecordsGroup" /> has child objects.
	/// </summary>
	private static bool HasChildren(RecordsGroup? group) => group?.Children.Count > 0;

	/// <summary>
	/// <c>True</c> when <see cref="RecordsGroup" /> has child <see cref="RecordsGroup" />.
	/// </summary>
	private static bool HasGroups(RecordsGroup? group)
	{
		return group?
			.Children
			.OfType<RecordsGroup>()
			.Any() ?? false;
	}

	/// <summary>
	/// Adds <paramref name="record" /> at the end of <paramref name="group" />, or of the records without one, selects it and
	/// saves the records; with <paramref name="scrollToRecord" /> the view also scrolls to the record.
	/// </summary>
	private async Task AddRecordAsync(
		DatasetRecordBase record,
		RecordsGroup? group,
		bool scrollToRecord)
	{
		DatasetRecordTree.Add(Records, record, group);

		SelectedRecord = record;

		// The save does not wait for the scroll, and a failure of the scroll comes out after the save.
		Task shown = scrollToRecord
			? _dispatcher.PostAsync(() => ScrollToRecord(record), UiPriority.Background)
			: Task.CompletedTask;

		await SaveContentsAsync(FileContentsChange.Edit).ConfigureAwait(false);

		await shown.ConfigureAwait(false);
	}

	/// <summary>
	/// Sorts the records of a group, or the whole list without one, in a direction once the user agrees.
	/// </summary>
	private async Task ConfirmAndSortAsync(RecordsGroup? group, ListSortDirection direction)
	{
		string question = string.Concat(direction switch
		{
			ListSortDirection.Ascending => Strings.SortAscending,
			ListSortDirection.Descending => Strings.SortDescending,
			_ => throw new ArgumentOutOfRangeException(nameof(direction))
		}, "?");

		if (!await _confirmationPrompt
			.RequestYesNoAsync(question, isSensitive: IsEncrypted)
			.ConfigureAwait(true))
		{
			return;
		}

		await SortAsync(group, direction).ConfigureAwait(false);
	}

	/// <inheritdoc cref="DeleteRecordAsync(DatasetRecordBase)" />
	private async Task DeleteRecordAsync(DatasetRecordBase record, string? questionText)
	{
		if (!await _confirmationPrompt
			.RequestYesNoAsync($"{Strings.Delete} {QuoteBuilder.Build(questionText)}?", isSensitive: IsEncrypted)
			.ConfigureAwait(true))
		{
			return;
		}

		await DeleteRecordAsync(record).ConfigureAwait(false);
	}

	/// <summary>
	/// Composes the header of a dialog that adds a record: <paramref name="toDataset" /> with the name of the dataset, or
	/// <paramref name="toGroup" /> with the name of <paramref name="group" />.
	/// </summary>
	private string GetAddHeader(
		string toDataset,
		string toGroup,
		RecordsGroup? group)
	{
		return group is null
			? ObjectHeaderBuilder.Build(toDataset, FileName ?? string.Empty)
			: BuildRecordHeader(toGroup, group);
	}

	/// <summary>
	/// <c>True</c> when <see cref="Records" /> has elements.
	/// </summary>
	private bool HasRecords() => Records.Count != 0;

	/// <summary>
	/// Tells the other parts of the application that values may have been hidden.
	/// </summary>
	private void NotifyValuesHidden() => _messenger.Send(new DatasetValuesHiddenMessage(FileId, Records));

	/// <summary>
	/// Saves the records, which also hold an earlier change whose save failed; <c>false</c> when they are not saved.
	/// </summary>
	private async Task<bool> SaveContentsAsync(FileContentsChange change, CancellationToken token = default)
	{
		if (IsReadOnly || IsContentUnavailable)
		{
			return false;
		}

		// An edit whose save failed goes with these records, so they are written as an edit.
		if (_unsavedChange == FileContentsChange.Edit)
		{
			change = FileContentsChange.Edit;
		}

		byte[] contents = _jsonSerializer.SerializeToUtf8Bytes(Records);

		try
		{
			bool isWritten = await SaveContentsAsync(contents, change, token).ConfigureAwait(false);

			_unsavedChange = isWritten ? null : change;

			return isWritten;
		}
		finally
		{
			contents.ZeroMemory();
		}
	}

	/// <summary>
	/// Asks the view to scroll to a record.
	/// </summary>
	private void ScrollToRecord(DatasetRecordBase record)
	{
		// The dataset may have closed while its dialog faded out.
		if (IsDisposed)
		{
			return;
		}

		_scrollToRecordSignal.OnNext(record);
	}
	#endregion
}
