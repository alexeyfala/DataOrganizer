using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Helpers;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Helpers;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.UI.Dto;
using DynamicData.Binding;
using Serilog;
using System;
using System.Globalization;
using System.Reactive;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// View model for <c>EmbeddedFileEditorView</c>.
/// </summary>
internal sealed partial class EmbeddedFileEditorViewModel : EmbeddedEditorViewModelBase, IRecipient<OpenAtTargetMessage>
{
	#region Properties
	/// <summary>
	/// The text of the file with its encoding and the switches of the editor; the language that the extension of the file
	/// gives is its default one.
	/// </summary>
	public DocumentEditorViewModel Editor { get; }

	/// <summary>
	/// Asks the text to take the keyboard focus.
	/// </summary>
	public IObservable<Unit> FocusSignal => _focusSignal;

	/// <summary>
	/// Places of the text for the view to show.
	/// </summary>
	public IObservable<TextPlace> ShowPlaceSignal => _showPlaceSignal;
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Reads the contents, the split and the stored editor state once, then shows the place that waits for the file.
	/// </summary>
	[RelayCommand]
	internal async Task EditorLoadedAsync()
	{
		if (IsInitialized)
		{
			return;
		}

		// The file keeps the split for the session only, apart from the editor state in the database.
		if (_editorSplits.Find(FileId) is { } split)
		{
			Editor.SplitShare = split;

			Editor.IsSplit = true;
		}

		await LoadAsync().ConfigureAwait(true);

		ShowTarget();
	}
	#endregion

	#region Data
	/// <inheritdoc cref="IEditorSplitStore" />
	private readonly IEditorSplitStore _editorSplits;

	/// <inheritdoc cref="IEditorTargets" />
	private readonly IEditorTargets _editorTargets;

	/// <inheritdoc cref="IDocumentEncodingSwitcher" />
	private readonly IDocumentEncodingSwitcher _encodingSwitcher;

	/// <inheritdoc cref="FocusSignal" />
	private readonly Subject<Unit> _focusSignal = new();

	/// <inheritdoc cref="Lock" />
	private readonly Lock _mutex = new();

	/// <inheritdoc cref="ShowPlaceSignal" />
	private readonly Subject<TextPlace> _showPlaceSignal = new();

	/// <inheritdoc cref="ISyntaxRegistry" />
	private readonly ISyntaxRegistry _syntaxRegistry;

	/// <inheritdoc cref="ITypingPauseFactory" />
	private readonly ITypingPauseFactory _typingPauseFactory;

	/// <inheritdoc cref="ContentsWriteQueue" />
	private readonly ContentsWriteQueue _writeQueue;

	/// <summary>
	/// Pause in typing after which the text is saved; made at the first edit.
	/// </summary>
	private ITypingPause? _typingPause;
	#endregion

	#region Constructors
	/// <summary>
	/// Creates the editor over an empty text and saves its state and its split as they change;
	/// a new encoding reads the text again.
	/// </summary>
	public EmbeddedFileEditorViewModel(
		IDbFailureReporter dbFailureReporter,
		IDocumentEncodingSwitcher encodingSwitcher,
		IDocumentTextFactory documentTextFactory,
		IEditorSplitStore editorSplits,
		IEditorStateStore editorStateStore,
		IEditorTargets editorTargets,
		IFileContentsOpener fileContentsOpener,
		IFileContentsWriter fileContentsWriter,
		IJsonSerializer jsonSerializer,
		ILogger logger,
		IMessenger messenger,
		INotificationService notification,
		ISessionReadOnlyMode sessionReadOnlyMode,
		ISyntaxRegistry syntaxRegistry,
		ITaskExceptionHandler exceptionHandler,
		ITypingPauseFactory typingPauseFactory) : base(
			dbFailureReporter,
			editorStateStore,
			fileContentsOpener,
			fileContentsWriter,
			jsonSerializer,
			logger,
			messenger,
			notification,
			sessionReadOnlyMode,
			exceptionHandler)
	{
		_encodingSwitcher = encodingSwitcher;

		Editor = new(documentTextFactory.Create());

		_editorSplits = editorSplits;

		_editorTargets = editorTargets;

		_syntaxRegistry = syntaxRegistry;

		_typingPauseFactory = typingPauseFactory;

		_writeQueue = new(WriteContentsAsync);

		// A change of a value that the editor state keeps saves the state.
		Editor
			.WhenAnyPropertyChanged(
				nameof(DocumentEditorViewModel.FontSize),
				nameof(DocumentEditorViewModel.ShowEndOfLine),
				nameof(DocumentEditorViewModel.ShowSpaces),
				nameof(DocumentEditorViewModel.ShowTabs),
				nameof(DocumentEditorViewModel.SyntaxLanguage),
				nameof(DocumentEditorViewModel.ViewState),
				nameof(DocumentEditorViewModel.WordWrap))
			.Subscribe(_ => TrySavePersistentEditorState())
			.DisposeWith(_disposables);

		Editor
			.WhenAnyPropertyChanged(
				nameof(DocumentEditorViewModel.IsSplit),
				nameof(DocumentEditorViewModel.SplitShare))
			.Subscribe(_ => StoreEditorSplit())
			.DisposeWith(_disposables);

		// A choice of another encoding reads the text again.
		Editor
			.WhenValueChanged(x => x.Encoding, notifyOnInitialValue: false)
			.Subscribe(x => _exceptionHandler.Watch(ChangeEncodingAsync(x)))
			.DisposeWith(_disposables);

		_disposables.Add(_focusSignal);

		_disposables.Add(_showPlaceSignal);
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="IDocumentText.Changed" /> handler.
	/// </summary>
	private void Document_Changed()
	{
		_typingPause ??= _typingPauseFactory
			.Create(SaveTypedText)
			.DisposeWith(_disposables);

		_typingPause.Restart();
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Receive(OpenAtTargetMessage message)
	{
		// An editor that still loads its text takes its place after that, and a place in another file waits for its own editor.
		if (!IsInitialized)
		{
			return;
		}

		ShowTarget();
	}

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		// No pause in typing comes after the close, so an edit still waiting for one is queued now.
		QueuePendingChanges();

		_writeQueue.Complete();

		base.AfterDispose();
	}

	/// <inheritdoc />
	protected override async Task<bool> FlushAsync(CancellationToken token = default)
	{
		// While the contents are loading the document is still empty, and queuing its text would overwrite the file.
		// Nor is anything written over contents that could not be read.
		if (!IsInitialized || IsContentUnavailable)
		{
			return true;
		}

		// The text waits for a pause in typing, so the newest text may not be queued yet. The read-only mode queued it
		// as it turned on and saves no change made after.
		if (!IsReadOnly)
		{
			EnqueueSave();
		}

		// A text that the encoding of the file cannot hold stays unsaved as well.
		return await _writeQueue
			.WaitUntilProcessedAsync(token)
			.ConfigureAwait(true) && !_writeQueue.HasFailed && !Editor.Codec.IsTextOutsideEncoding;
	}

	/// <inheritdoc />
	protected override async Task LoadContentsAsync(byte[] contents)
	{
		try
		{
			// The state comes before the text, as it holds the encoding chosen for the text.
			FileEditorState? state = await ReadEditorStateAsync(CreateEditorState()).ConfigureAwait(true);

			// Contents that are not text, or that their encoding would not write back the same, would overwrite the file.
			if (Editor.Codec.Read(contents, state?.Encoding) is not { } text)
			{
				IsContentUnavailable = true;

				_notification.ShowWarningSnackbar(FileContentsMessages.NotText(FileName));

				_logger.LogWarning($@"{Strings.NonTextFileContents} of file ""{FileId}""");

				return;
			}

			Editor.ReplaceText(text);

			// The pauses in typing are followed from the loaded text on, so the load itself saves nothing.
			Editor
				.Document
				.Changed
				.Subscribe(_ => Document_Changed())
				.DisposeWith(_disposables);

			Editor.DefaultSyntaxLanguage = _syntaxRegistry.FindLanguage(FileName);

			// The language comes after the text, so the highlighting starts on the document it colors.
			Editor.SyntaxLanguage = Editor.DefaultSyntaxLanguage;

			_writeQueue.SetStored(contents);

			ApplyEditorState(state);

			_exceptionHandler.Watch(Task.Run(() => _writeQueue.RunAsync()));

			_logger.LogInformation($@"Content is initialized in ""{GetType().Name}""");
		}
		finally
		{
			contents.ZeroMemory();
		}
	}

	/// <inheritdoc />
	protected override void QueuePendingChanges()
	{
		// While the contents are loading the document is still empty, and queuing its text would overwrite the file.
		if (!IsEditingEnabled)
		{
			return;
		}

		EnqueueSave();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Restores the editor state read from the database.
	/// </summary>
	private void ApplyEditorState(FileEditorState? state)
	{
		if (state is not { } value)
		{
			return;
		}

		EditorStateMapper.Apply(Editor, value, _syntaxRegistry);

		_logger.LogDebug(
			$@"Editor state of ""{FileId}"" is initialized:{value.GetPropertyValues(true)}");
	}

	/// <summary>
	/// Reads the text again from the same bytes in the encoding chosen for it and keeps the choice in the editor state; an
	/// encoding that cannot read them leaves the text as it was.
	/// </summary>
	private async Task ChangeEncodingAsync(string? encoding)
	{
		if (!await _encodingSwitcher
			.SwitchAsync(
				Editor,
				encoding,
				SnackbarHostIdentifiers.Main,
				$@"file ""{FileId}""")
			.ConfigureAwait(true))
		{
			return;
		}

		TrySavePersistentEditorState();
	}

	/// <summary>
	/// Creates <see cref="FileEditorState" /> from the view model.
	/// </summary>
	private FileEditorState CreateEditorState()
	{
		return EditorStateMapper.Create(
			Editor,
			Editor.Codec.StoredEncoding,
			IsEncrypted);
	}

	/// <summary>
	/// Queues the current text of the document for saving in the encoding of the file; a text with a character that the
	/// encoding does not have stays unsaved.
	/// </summary>
	private void EnqueueSave()
	{
		bool wasTextOutsideEncoding = Editor
			.Codec
			.IsTextOutsideEncoding;

		// The byte order mark taken off the text on load goes back in front of it.
		if (Editor.Codec.Encode(Editor.Document.Text, out string? missingCharacter) is not { } contents)
		{
			// The warning comes once, not after every pause in typing, until the text fits again.
			if (missingCharacter is not null && !wasTextOutsideEncoding)
			{
				_notification.ShowWarningSnackbar(string.Format(
					CultureInfo.CurrentCulture,
					Strings.CharacterNotInEncodingFormat,
					missingCharacter,
					Editor.Codec.EncodingName));

				_logger.LogWarning(
					$@"The text of file ""{FileId}"" does not fit {Editor.Codec.EncodingName} and is not saved");
			}

			return;
		}

		_writeQueue.Enqueue(contents);
	}

	/// <summary>
	/// Queues the typed text for saving once typing pauses; nothing is saved over contents that could not be read or in the
	/// read-only mode.
	/// </summary>
	private void SaveTypedText()
	{
		if (IsContentUnavailable || IsReadOnly)
		{
			return;
		}

		EnqueueSave();
	}

	/// <summary>
	/// Shows the place that waits for the file, by the nearest match of its query, and gives the text the focus; the user is
	/// told when the text has no such match any more.
	/// </summary>
	private void ShowTarget()
	{
		// Taken first: contents that did not load, or a tab closed meanwhile, leave no place for the next opening.
		if (_editorTargets.Take(FileId) is not { } target || IsContentUnavailable || IsDisposed)
		{
			return;
		}

		if (TextQueryFinder.FindNearest(Editor.Document.Text, target.Query, target.Offset) is { } start)
		{
			_showPlaceSignal.OnNext(new(start, target.Query.Text.Length));
		}
		else
		{
			_notification.ShowWarningSnackbar($"{Strings.MatchNotFound}: {QuoteBuilder.Build(FileName)}");
		}

		_focusSignal.OnNext(Unit.Default);
	}

	/// <summary>
	/// Keeps the split of the document for the file while the application runs.
	/// </summary>
	private void StoreEditorSplit() => _editorSplits.Set(FileId, Editor.IsSplit ? Editor.SplitShare : null);

	/// <summary>
	/// Persists the editor state once the editor is ready.
	/// </summary>
	private void TrySavePersistentEditorState()
	{
		lock (_mutex)
		{
			// The view may still report its state for a moment after the file has been closed.
			if (!CanSaveEditorState)
			{
				return;
			}

			SaveEditorState(CreateEditorState());
		}
	}

	/// <summary>
	/// Writes the contents of the text as an edit; <c>false</c> when they did not reach the database.
	/// </summary>
	private Task<bool> WriteContentsAsync(byte[] contents) => SaveContentsAsync(contents, FileContentsChange.Edit);
	#endregion
}
