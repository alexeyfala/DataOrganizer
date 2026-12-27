using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Extensions;
using DataOrganizer.UI.Messages.Documents;
using System;
using System.Reactive;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.ViewModels.Windows;

/// <summary>
/// View model for <c>ConsoleWindow</c>.
/// </summary>
internal sealed partial class ConsoleViewModel : ObservableDisposableBase
{
	#region Properties
	/// <summary>
	/// The log records shown in the console.
	/// </summary>
	public ILogText Document { get; }

	/// <inheritdoc cref="FileEditorState.FontSize" />
	[ObservableProperty]
	public partial double FontSize { get; set; }

	/// <summary>
	/// Indicates that recording should be paused.
	/// </summary>
	[ObservableProperty]
	public partial bool IsPaused { get; set; }

	/// <summary>
	/// <c>True</c> when settings are saved.
	/// </summary>
	public bool IsSaved { get; set; }

	/// <inheritdoc cref="FileEditorState.WordWrap" />
	[ObservableProperty]
	public partial bool WordWrap { get; set; }
	#endregion

	#region Partial
	/// <summary>
	/// Called when <see cref="IsPaused" /> changes.
	/// </summary>
	partial void OnIsPausedChanged(bool value)
	{
		if (value)
		{
			return;
		}

		ReadFromLog();
	}
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Clears the log.
	/// </summary>
	[RelayCommand]
	private void Clear() => Document.Clear();

	/// <summary>
	/// Opens the application data directory.
	/// </summary>
	[RelayCommand]
	private void OpenAppDataDirectory() => _directoryAccessor.OpenDirectory(_appEnvironment.AppDataDirectoryPath);

	/// <inheritdoc cref="IDirectoryAccessor.OpenAppDirectory" />
	[RelayCommand]
	private void OpenAppDirectory() => _directoryAccessor.OpenAppDirectory();

	/// <summary>
	/// Shows the content search of the main window with the text selected in the log.
	/// </summary>
	[RelayCommand]
	private void ShowContentSearch()
	{
		_messenger.Send(new ShowContentSearchMessage(_messenger.RequestSelectedText(SelectedTextSource.Console)?.Text));
	}
	#endregion

	#region Data
	/// <summary>
	/// The largest number of lines the log keeps.
	/// </summary>
	private const int MaxLineCount = 999_999;

	/// <inheritdoc cref="IAppEnvironment" />
	private readonly IAppEnvironment _appEnvironment;

	/// <inheritdoc cref="IConsoleLog" />
	private readonly IConsoleLog _consoleLog;

	/// <inheritdoc cref="IDirectoryAccessor" />
	private readonly IDirectoryAccessor _directoryAccessor;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;
	#endregion

	#region Constructors
	/// <summary>
	/// Starts from the stored font size and word wrap, or from the defaults, shows the text of the log and reads its
	/// records, the earlier ones first.
	/// </summary>
	public ConsoleViewModel(
		IAppEnvironment appEnvironment,
		IConsoleLog consoleLog,
		IDirectoryAccessor directoryAccessor,
		IDispatcherAccessor dispatcher,
		ILogText logText,
		IMessenger messenger,
		IWindowSettingsStore windowSettings)
	{
		_appEnvironment = appEnvironment;

		_consoleLog = consoleLog;

		_directoryAccessor = directoryAccessor;

		_dispatcher = dispatcher;

		_messenger = messenger;

		Document = logText;

		// The window binds the model as it is created, so the model starts from its stored view or from the defaults.
		ConsoleWindowSettings settings = windowSettings.Read<ConsoleWindowSettings>() ?? new();

		FontSize = Math.Clamp(settings.FontSize, FileEditorState.MinFontSize, FileEditorState.MaxFontSize);

		WordWrap = settings.WordWrap;

		// The records written before the console existed come with the first read. The pause is checked on the UI
		// thread, which owns the document and sets the pause, so a record posted just before a pause waits with the
		// ones written after it.
		_consoleLog
			.Written
			.StartWith(Unit.Default)
			.Subscribe(_ => _dispatcher.Post(ReadFromLog, UiPriority.Background))
			.DisposeWith(_disposables);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves the records of the console log into <see cref="Document" /> unless recording is paused.
	/// </summary>
	private void ReadFromLog()
	{
		if (IsPaused)
		{
			return;
		}

		foreach (string record in _consoleLog.TakeAll())
		{
			Document.Append(record, MaxLineCount);
		}
	}
	#endregion
}
