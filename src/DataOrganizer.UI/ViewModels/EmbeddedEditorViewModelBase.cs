using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.UI.Helpers;
using Serilog;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// Base of the view models of the editors that show a file opened in the built-in editor.
/// </summary>
internal abstract partial class EmbeddedEditorViewModelBase :
	ObservableDisposableBase,
	IRecipient<EditorReadOnlyModeChangedMessage>,
	IRecipient<FlushEditorsMessage>,
	IRecipient<OpenAtTargetMessage>
{
	#region Properties
	/// <summary>
	/// The identifier of the file being edited.
	/// </summary>
	public Guid FileId { get; private set; }

	/// <summary>
	/// Name of the file.
	/// </summary>
	public string? FileName { get; private set; }

	/// <summary>
	/// Asks the contents to take the keyboard focus.
	/// </summary>
	public IObservable<Unit> FocusSignal => _focusSignal;

	/// <summary>
	/// <c>True</c> when the contents could not be read, which closes the editor for changes
	/// so that nothing is written over what was not read.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEditingEnabled))]
	public partial bool IsContentUnavailable { get; protected set; }

	/// <summary>
	/// <c>True</c> when the contents can be edited: the read-only mode is off,
	/// and the contents are loaded and readable.
	/// </summary>
	public bool IsEditingEnabled => !IsReadOnly && IsInitialized && !IsContentUnavailable;

	/// <summary>
	/// <c>True</c> when the file contents are encrypted with a session key.
	/// </summary>
	public bool IsEncrypted => _keeperId is not null;

	/// <summary>
	/// <c>True</c> when the editor has been initialized at least once.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEditingEnabled))]
	public partial bool IsInitialized { get; protected set; }

	/// <summary>
	/// <c>True</c> when the read-only mode is on.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEditingEnabled))]
	public partial bool IsReadOnly { get; set; }

	/// <summary>
	/// Kind of the file: a text file or a dataset.
	/// </summary>
	public EntityKind Kind { get; private set; }

	/// <summary>
	/// <c>True</c> while a change of the editor state is saved: the contents are loaded and readable, and the editor is
	/// open.
	/// </summary>
	protected bool CanSaveEditorState => IsInitialized && !IsContentUnavailable && !IsDisposed;
	#endregion

	#region Partial
	/// <summary>
	/// Called before <see cref="IsReadOnly" /> changes.
	/// </summary>
	partial void OnIsReadOnlyChanging(bool value)
	{
		// The mode keeps a pause in typing from saving, so an edit still waiting for one is queued now.
		if (!value)
		{
			return;
		}

		QueuePendingChanges();
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Displays object in the list.
	/// </summary>
	[RelayCommand]
	private void ShowInList() => _messenger.Send(new ShowInEditorMessage(FileId));
	#endregion

	#region Data
	/// <inheritdoc cref="ITaskExceptionHandler" />
	protected readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="IJsonSerializer" />
	protected readonly IJsonSerializer _jsonSerializer;

	/// <inheritdoc cref="ILogger" />
	protected readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	protected readonly IMessenger _messenger;

	/// <inheritdoc cref="INotificationService" />
	protected readonly INotificationService _notification;

	/// <inheritdoc cref="IDbFailureReporter" />
	private readonly IDbFailureReporter _dbFailureReporter;

	/// <inheritdoc cref="IEditorStateStore" />
	private readonly IEditorStateStore _editorStateStore;

	/// <inheritdoc cref="IEditorTargets" />
	private readonly IEditorTargets _editorTargets;

	/// <inheritdoc cref="IFileContentsOpener" />
	private readonly IFileContentsOpener _fileContentsOpener;

	/// <inheritdoc cref="IFileContentsWriter" />
	private readonly IFileContentsWriter _fileContentsWriter;

	/// <inheritdoc cref="FocusSignal" />
	private readonly Subject<Unit> _focusSignal = new();

	/// <inheritdoc cref="ISessionReadOnlyMode" />
	private readonly ISessionReadOnlyMode _sessionReadOnlyMode;

	/// <summary>
	/// Editor state to start from.
	/// </summary>
	private string? _initialEditorState;

	/// <summary>
	/// Identifier of the password keeper holding the key of the file.
	/// </summary>
	private Guid? _keeperId;

	/// <summary>
	/// The editor state last persisted to the database.
	/// Intended to skip persistence when the state matches what is already stored.
	/// </summary>
	private string? _lastSavedEditorState;

	/// <summary>
	/// Callback that reports the editor state.
	/// </summary>
	private Action<string>? _setEditorStateCallback;

	/// <summary>
	/// Callback that reports the date of change written with an edit of the contents.
	/// </summary>
	private Action<DateTime>? _setUpdatedAtCallback;
	#endregion

	#region Constructors
	/// <summary>
	/// Registers the editor for its messages.
	/// </summary>
	protected EmbeddedEditorViewModelBase(
		IDbFailureReporter dbFailureReporter,
		IEditorStateStore editorStateStore,
		IEditorTargets editorTargets,
		IFileContentsOpener fileContentsOpener,
		IFileContentsWriter fileContentsWriter,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		IMessenger messenger,
		INotificationService notification,
		ISessionReadOnlyMode sessionReadOnlyMode,
		ITaskExceptionHandler exceptionHandler)
	{
		_dbFailureReporter = dbFailureReporter;

		_editorStateStore = editorStateStore;

		_editorTargets = editorTargets;

		_exceptionHandler = exceptionHandler;

		_fileContentsOpener = fileContentsOpener;

		_fileContentsWriter = fileContentsWriter;

		_jsonSerializer = jsonSerializer;

		_logger = logger;

		_messenger = messenger;

		_notification = notification;

		_sessionReadOnlyMode = sessionReadOnlyMode;

		_disposables.Add(_focusSignal);

		messenger.RegisterAll(this);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Takes the file to edit and the read-only mode of the work session.
	/// </summary>
	public virtual void Initialize(EmbeddedEditorSetup setup)
	{
		FileId = setup.FileId;

		FileName = setup.FileName;

		_initialEditorState = setup.InitialEditorState;

		_keeperId = setup.KeeperId;

		Kind = setup.Kind;

		_setEditorStateCallback = setup.SetEditorStateCallback;

		_setUpdatedAtCallback = setup.SetUpdatedAtCallback;

		IsReadOnly = _sessionReadOnlyMode.IsReadOnly;
	}

	/// <inheritdoc />
	public void Receive(EditorReadOnlyModeChangedMessage message)
	{
		IsReadOnly = message.IsReadOnly;
	}

	/// <inheritdoc />
	public void Receive(FlushEditorsMessage message) => message.Reply(FlushAsync(message.CancellationToken));

	/// <inheritdoc />
	public void Receive(OpenAtTargetMessage message)
	{
		// An editor that still loads its contents takes its place after that, and a place in another file waits for its own
		// editor.
		if (!IsInitialized)
		{
			return;
		}

		ShowTarget();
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
	}

	/// <summary>
	/// Persists the pending changes of the editor; <c>false</c> when the contents could not be saved.
	/// </summary>
	protected virtual Task<bool> FlushAsync(CancellationToken token = default) => Task.FromResult(true);

	/// <summary>
	/// Reads the contents, hands the opened ones to <see cref="LoadContentsAsync" /> and shows the place that waits for the
	/// file; contents that cannot be read, opened or loaded close the editor for changes and give <c>false</c>. The loading
	/// ends either way.
	/// </summary>
	protected async Task<bool> LoadAsync()
	{
		try
		{
			byte[]? contents = await _fileContentsOpener
				.OpenAsync(FileId, _keeperId, FileName, Kind)
				.ConfigureAwait(true);

			if (contents is null)
			{
				// Nothing was opened, so the editor stays closed rather than saving over what it does not hold.
				IsContentUnavailable = true;

				return false;
			}

			await LoadContentsAsync(contents).ConfigureAwait(true);

			return true;
		}
		catch (Exception ex)
		{
			IsContentUnavailable = true;

			_logger.LogException(ex, breakInDebugger: false);

			_notification.ShowErrorSnackbar(Strings.FailedToProcessContents);

			return false;
		}
		finally
		{
			// Before the loading ends, as the view of a dataset takes its stored place at that moment.
			ShowTarget();

			IsInitialized = true;
		}
	}

	/// <summary>
	/// Takes the opened contents into the editor, which wipes them.
	/// </summary>
	protected abstract Task LoadContentsAsync(byte[] contents);

	/// <summary>
	/// Queues for saving the changes that still wait for a pause in typing.
	/// </summary>
	protected virtual void QueuePendingChanges()
	{
	}

	/// <summary>
	/// Reads the stored editor state; <c>null</c> when there is none or it cannot be read, and then
	/// <paramref name="replacement" /> takes its place unless the read-only mode is on.
	/// </summary>
	protected async Task<TState?> ReadEditorStateAsync<TState>(TState replacement) where TState : struct
	{
		string? value = _initialEditorState ?? await _editorStateStore
			.ReadAsync(FileId)
			.ConfigureAwait(false);

		if (value is null)
		{
			return null;
		}

		try
		{
			return _jsonSerializer.Deserialize<TState>(value, JsonDefaults.StrictReadOptions);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex, breakInDebugger: false);

			if (!IsReadOnly)
			{
				string json = _jsonSerializer.Serialize(replacement, JsonDefaults.Options);

				await SaveEditorStateAsync(json).ConfigureAwait(false);
			}

			return null;
		}
	}

	/// <summary>
	/// Saves the contents of the file, encrypted when it is protected, and reports the date of change of an edit;
	/// <c>false</c> when they are not saved, which the user is told of.
	/// </summary>
	protected async Task<bool> SaveContentsAsync(
		byte[] contents,
		FileContentsChange change,
		CancellationToken token = default)
	{
		FileContentsWriting writing;

		try
		{
			writing = await _fileContentsWriter
				.WriteAsync(FileId, _keeperId, contents, change, token)
				.ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			_dbFailureReporter.Report(ex, Strings.FailedToSaveFileContents);

			return false;
		}

		if (writing.UpdatedAt is { } updatedAt)
		{
			_setUpdatedAtCallback?.Invoke(updatedAt);
		}

		switch (writing.Status)
		{
			case FileContentsWriteStatus.Closed:
				_logger.LogError($@"The key of the session refused to encrypt the contents of file ""{FileId}"".");

				_notification.ShowErrorSnackbar(Strings.FailedToProcessContents);

				return false;

			case FileContentsWriteStatus.Missing:
				_logger.LogWarning($@"File ""{FileId}"" is no longer in the database; its changes are not saved.");

				_notification.ShowErrorSnackbar(Strings.FileIsMissingChangesNotSaved);

				return false;

			default:
				return true;
		}
	}

	/// <summary>
	/// Reports the editor state to the file and saves it, unless the read-only mode is on or it is the state saved last.
	/// </summary>
	protected void SaveEditorState<TState>(TState state) where TState : struct
	{
		string json = _jsonSerializer.Serialize(state, JsonDefaults.Options);

		_setEditorStateCallback?.Invoke(json);

		if (IsReadOnly || IsLastEditorStateEqualTo(json))
		{
			return;
		}

		_lastSavedEditorState = json;

		_exceptionHandler.Watch(SaveEditorStateAsync(json));
	}

	/// <summary>
	/// Shows a place in the loaded contents; <c>false</c> when they no longer hold what was found there.
	/// </summary>
	protected abstract bool TryShow(EditorTargetBase target);
	#endregion

	#region Helpers
	/// <summary>
	/// <c>True</c> when <paramref name="current"/> is equal to <see cref="_lastSavedEditorState" />.
	/// </summary>
	private bool IsLastEditorStateEqualTo(string current)
	{
		return string.Equals(
			_lastSavedEditorState,
			current,
			StringComparison.Ordinal);
	}

	/// <summary>
	/// Saves <see cref="FileEntity.EditorState" /> in the database.
	/// </summary>
	private Task SaveEditorStateAsync([StringSyntax(StringSyntaxAttribute.Json)] string json)
	{
		return _editorStateStore.WriteAsync(FileId, json);
	}

	/// <summary>
	/// Shows the place that waits for the file and gives the contents the focus; the user is told when what was found there is
	/// gone.
	/// </summary>
	private void ShowTarget()
	{
		// Taken first: contents that did not load, or a tab closed meanwhile, leave no place for the next opening.
		if (_editorTargets.Take(FileId) is not { } target || IsContentUnavailable || IsDisposed)
		{
			return;
		}

		if (!TryShow(target))
		{
			_notification.ShowWarningSnackbar($"{Strings.MatchNotFound}: {QuoteBuilder.Build(FileName)}");
		}

		_focusSignal.OnNext(Unit.Default);
	}
	#endregion
}
