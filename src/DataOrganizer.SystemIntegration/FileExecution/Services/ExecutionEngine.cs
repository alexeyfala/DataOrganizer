using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Extensions;
using DataOrganizer.Shared.Threading.Helpers;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Helpers;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Abstractions;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <inheritdoc cref="IExecutionEngine" />
internal sealed class ExecutionEngine : IAsyncDisposable, IExecutionEngine
{
	#region Data
	/// <inheritdoc cref="IAppResolver" />
	private readonly IAppResolver _appResolver;

	/// <inheritdoc cref="IFileChangeTracker" />
	private readonly IFileChangeTracker _changeTracker;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="ConcurrentDictionary{TKey, TValue}" />
	private readonly ConcurrentDictionary<Guid, ExecutingFileInfo> _executingFiles = [];

	/// <inheritdoc cref="IFileEraser" />
	private readonly IFileEraser _fileEraser;

	/// <inheritdoc cref="IFileLockChecker" />
	private readonly IFileLockChecker _fileLockChecker;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="IExecutingFileHolderFinder" />
	private readonly IExecutingFileHolderFinder _holderFinder;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IProcessLauncher" />
	private readonly IProcessLauncher _processLauncher;

	/// <inheritdoc cref="ISandboxPaths" />
	private readonly ISandboxPaths _sandboxPaths;

	/// <inheritdoc cref="SemaphoreSlim" />
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// <c>True</c> when the service has already been disposed.
	/// </summary>
	private bool _isDisposed;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ExecutionEngine" /> class.
	/// </summary>
	public ExecutionEngine(
		IAppResolver appResolver,
		IExecutingFileHolderFinder holderFinder,
		IFileChangeTracker changeTracker,
		IFileEraser fileEraser,
		IFileLockChecker fileLockChecker,
		IFileSystem fileSystem,
		ILogger logger,
		INotificationService notification,
		IProcessLauncher processLauncher,
		ISandboxPaths sandboxPaths,
		ITaskExceptionHandler exceptionHandler,
		TimeProvider timeProvider)
	{
		_appResolver = appResolver;

		_changeTracker = changeTracker;

		_exceptionHandler = exceptionHandler;

		_fileEraser = fileEraser;

		_fileLockChecker = fileLockChecker;

		_fileSystem = fileSystem;

		_holderFinder = holderFinder;

		_logger = logger;

		_notification = notification;

		_processLauncher = processLauncher;

		_sandboxPaths = sandboxPaths;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task CloseAsync(Guid id)
	{
		// Stryker disable once Block,Statement : a disposed engine has disposed its semaphore, which ends the call below
		if (IsDisposed())
		{
			return;
		}

		using SemaphoreLock held = await TryLockAsync().ConfigureAwait(false);

		if (!held.IsHeld)
		{
			return;
		}

		try
		{
			// Stryker disable once Block,Statement : the dispose that got in first closes every file all the same
			if (IsDisposed())
			{
				return;
			}

			// Stryker disable once Block,Statement : without it the missing info ends the call in the catch below
			if (!_executingFiles.TryRemove(id, out ExecutingFileInfo? info))
			{
				_logger.LogError($@"Cannot find file information for id ""{id}""");

				return;
			}

			await StopTrackerAndDisposeCancellationAsync(
				info.Cancellation,
				info.TrackerTask,
				id).ConfigureAwait(false);

			KillFileProcesses(info, id);

			await WaitUntilReleasedAsync(info.FilePath, id).ConfigureAwait(false);

			TryEraseDirectory(info.DirectoryPath);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		// Stryker disable once Block,Statement : a second pass finds no files and disposes the disposed semaphore again
		if (Interlocked.Exchange(ref _isDisposed, true))
		{
			return;
		}

		// Drain in-flight ExecuteAsync / CloseAsync before iterating so the dictionary snapshot is stable. The cap keeps
		// shutdown bounded if some operation hangs; then the rest goes on best-effort after a log line.
		using CancellationTokenSource timeoutSource = new(TimeSpan.FromSeconds(10), _timeProvider);

		Task waiting = _semaphore.WaitAsync(timeoutSource.Token);

		await waiting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

		bool semaphoreAcquired = waiting.IsCompletedSuccessfully;

		// Stryker disable once Boolean : the branch only writes to the log
		if (!semaphoreAcquired)
		{
			_logger.LogWarning(
				$"{nameof(DisposeAsync)} could not acquire the semaphore within 10 seconds; proceeding without it.");
		}

		try
		{
			foreach (Guid id in _executingFiles.Keys)
			{
				// Stryker disable once Block,Statement : without it the missing info ends the round in the catch below
				if (!_executingFiles.TryRemove(id, out ExecutingFileInfo? info))
				{
					// A concurrent CloseAsync got there first and owns this entry now.
					continue;
				}

				try
				{
					await StopTrackerAndDisposeCancellationAsync(
						info.Cancellation,
						info.TrackerTask,
						id).ConfigureAwait(false);

					KillFileProcesses(info, id);

					TryEraseDirectory(info.DirectoryPath);
				}
				catch (Exception ex)
				{
					_logger.LogException(ex);
				}
			}
		}
		// Stryker disable once Block,Statement,Boolean : the flag stops later calls, so only a deadlock could show these
		finally
		{
			if (semaphoreAcquired)
			{
				_semaphore.Release();
			}

			_semaphore.Dispose();
		}
	}

	/// <inheritdoc />
	public async Task<bool> ExecuteAsync(ExecuteFileParameters parameters)
	{
		try
		{
			return await ExecuteCoreAsync(parameters).ConfigureAwait(false);
		}
		finally
		{
			// The plain text came with the parameters and nothing outside holds it any more:
			// the sandbox file has been written and the tracker keeps only a hash.
			parameters
				.Contents
				.ZeroMemory();
		}
	}

	/// <inheritdoc />
	public bool IsExecuting(Guid id) => _executingFiles.ContainsKey(id);
	#endregion

	#region Helpers
	/// <summary>
	/// Body of <see cref="ExecuteAsync" />, run while the plain text is still owned here.
	/// </summary>
	private async Task<bool> ExecuteCoreAsync(ExecuteFileParameters parameters)
	{
		if (IsDisposed())
		{
			return false;
		}

		if (_executingFiles.ContainsKey(parameters.File.Id))
		{
			// Stryker disable once Statement : only writes to the log
			LogDuplicateEntry(parameters.File.Id);

			return false;
		}

		string directoryPath = _sandboxPaths.GetFileDirectoryPath(parameters.File.Id);

		// The name has no directory components, so the file cannot be written outside its directory.
		string fileName = SandboxFileName.Create(parameters
			.File
			.Name);

		string filePath = Path.Combine(directoryPath, fileName);

		AppResolution app = await _appResolver
			.ResolveAsync(filePath, isSensitive: parameters.KeeperId is not null)
			.ConfigureAwait(false);

		if (app is CancelledAppResolution)
		{
			return false;
		}

		using SemaphoreLock held = await TryLockAsync().ConfigureAwait(false);

		if (!held.IsHeld)
		{
			return false;
		}

		try
		{
			if (IsDisposed())
			{
				return false;
			}

			if (_executingFiles.ContainsKey(parameters.File.Id))
			{
				// Stryker disable once Statement : only writes to the log
				LogDuplicateEntry(parameters.File.Id);

				return false;
			}

			AsyncRollbackScope scope = new(_logger);

			await using (scope.ConfigureAwait(false))
			{
				await PrepareSandboxAsync(
					directoryPath,
					filePath,
					parameters,
					scope).ConfigureAwait(false);

				IExecutingFileProcess? process = StartFileProcess(
					app,
					filePath,
					parameters.File.Id);

				scope.OnRollback(() => KillAndReleaseProcess(process, parameters.File.Id));

				(CancellationTokenSource cancellation, Task trackerTask) = StartChangeTracker(
					parameters,
					fileName,
					filePath,
					scope);

				// The check above ran under the same lock, so no other call has added the file since.
				_executingFiles[parameters.File.Id] = new()
				{
					Cancellation = cancellation,
					DirectoryPath = directoryPath,
					FilePath = filePath,
					Process = process,
					TrackerTask = trackerTask
				};

				if (IsDisposed())
				{
					_executingFiles.TryRemove(parameters.File.Id, out _);

					return false;
				}

				scope.Commit();

				_logger.LogInformation(
					$@"The file ""{parameters.File.Id}"" is opened{(parameters.IsReadOnly ? " in read-only mode" : string.Empty)}{(process is null ? string.Empty : $" by process {process.Id}")}");

				return true;
			}
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);

			_notification.ShowErrorSnackbar($"{Strings.FailedToOpenInOS} {QuoteBuilder.Build(parameters.File.Name)}");

			return false;
		}

		void LogDuplicateEntry(Guid fileId)
		{
			_logger.LogError(
				$@"An entry for file id ""{fileId}"" already exists in the executing files dictionary.");
		}
	}

	/// <summary>
	/// Programs that hold <paramref name="filePath" /> open; empty when none is found or the search fails.
	/// </summary>
	private IExecutingFileProcess[] FindHolders(string filePath)
	{
		try
		{
			return _holderFinder.FindHolders(filePath);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);

			return [];
		}
	}

	/// <summary>
	/// <c>True</c> after the service has been disposed.
	/// </summary>
	private bool IsDisposed() => Volatile.Read(ref _isDisposed);

	/// <summary>
	/// Kills <paramref name="process" /> unless it has ended, then releases it.
	/// </summary>
	private void KillAndReleaseProcess(IExecutingFileProcess? process, Guid fileId)
	{
		if (process is null)
		{
			return;
		}

		try
		{
			if (process.HasExited)
			{
				_logger.LogInformation($@"The process {process.Id} of the file ""{fileId}"" has already ended.");

				return;
			}

			process.Kill();

			_logger.LogInformation($@"The process {process.Id} of the file ""{fileId}"" is killed.");
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
		finally
		{
			process.Dispose();
		}
	}

	/// <summary>
	/// Kills the programs that hold the file of <paramref name="info" /> open, or its started process when none is found;
	/// the started process is released either way.
	/// </summary>
	private void KillFileProcesses(ExecutingFileInfo info, Guid fileId)
	{
		IExecutingFileProcess[] holders = FindHolders(info.FilePath);

		if (holders.Length == 0)
		{
			KillAndReleaseProcess(info.Process, fileId);

			return;
		}

		_logger.LogInformation($@"The file ""{fileId}"" is held by {holders.Length} process(es), which are killed instead of the started one.");

		foreach (IExecutingFileProcess holder in holders)
		{
			KillAndReleaseProcess(holder, fileId);
		}

		info
			.Process?
			.Dispose();
	}

	/// <summary>
	/// Creates the sandbox directory and writes the file, applies the read-only
	/// flag, and registers rollback actions on <paramref name="scope" /> to undo
	/// directory creation and file write on failure.
	/// </summary>
	private async Task PrepareSandboxAsync(
		string directoryPath,
		string filePath,
		ExecuteFileParameters parameters,
		AsyncRollbackScope scope)
	{
		scope.OnRollback(() => _fileSystem.Directory.Delete(directoryPath, recursive: true));

		_fileSystem
			.Directory
			.CreateDirectory(directoryPath);

		scope.OnRollback(() =>
		{
			_fileSystem.SetFileReadOnly(filePath, false);

			_fileEraser.EraseAndDeleteFile(filePath);
		});

		await _fileSystem
			.File
			.WriteAllBytesAsync(filePath, parameters.Contents)
			.ConfigureAwait(false);

		_fileSystem.SetFileReadOnly(filePath, parameters.IsReadOnly);
	}

	/// <summary>
	/// Starts the change tracker of a file that is not read-only and registers its stop on <paramref name="scope" />.
	/// </summary>
	private ChangeTrackerRun StartChangeTracker(
		ExecuteFileParameters parameters,
		string fileName,
		string filePath,
		AsyncRollbackScope scope)
	{
		CancellationTokenSource cancellation = new();

		Task trackerTask = Task.CompletedTask;

		try
		{
			if (!parameters.IsReadOnly)
			{
				TrackChangesParameters trackParameters = new()
				{
					File = parameters.File,
					FileName = fileName,
					FilePath = filePath,
					KeeperId = parameters.KeeperId,
					PreviousHash = CryptographicOperations.HashData(
						TrackChangesParameters.HashAlgorithm,
						parameters.Contents)
				};

				trackerTask = _changeTracker.TrackChangesAsync(trackParameters, cancellation.Token);

				_exceptionHandler.Watch(trackerTask);
			}
		}
		catch
		{
			try
			{
				cancellation.Cancel();
			}
			catch
			{
				// Ignored — best-effort cancellation only.
			}

			// Stryker disable once Statement : the source goes to nobody, so its disposal cannot be observed
			cancellation.Dispose();

			throw;
		}

		scope.OnRollback(() => StopTrackerAndDisposeCancellationAsync(
			cancellation,
			trackerTask,
			parameters.File.Id));

		return new ChangeTrackerRun(cancellation, trackerTask);
	}

	/// <summary>
	/// Starts the process that opens <paramref name="filePath" />: in the program the user chose, otherwise in the one the
	/// operating system assigns; <c>null</c> when no process of its own started.
	/// </summary>
	private IExecutingFileProcess? StartFileProcess(
		AppResolution app,
		string filePath,
		Guid fileId)
	{
		if (app is ChosenAppResolution chosen)
		{
			return _processLauncher.OpenFile(chosen.AppPath, filePath);
		}

		IExecutingFileProcess? process = _processLauncher.OpenFile(filePath);

		// Stryker disable once Equality : the branch only writes to the log
		if (process is null)
		{
			_logger.LogDebug(
				$@"File ""{fileId}"" was started without a process of its own: the operating system passed it to a program and gave no process back.");
		}

		return process;
	}

	/// <summary>
	/// Cancels <paramref name="cancellation" />, waits a bounded time for <paramref name="trackerTask" /> to exit, then
	/// disposes <paramref name="cancellation" />.
	/// </summary>
	private async Task StopTrackerAndDisposeCancellationAsync(
		CancellationTokenSource cancellation,
		Task trackerTask,
		Guid fileId)
	{
		try
		{
			await cancellation
				.CancelAsync()
				.ConfigureAwait(false);

			try
			{
				await trackerTask
					.WaitAsync(TimeSpan.FromSeconds(5), _timeProvider)
					.ConfigureAwait(false);
			}
			catch (TimeoutException)
			{
				_logger.LogWarning($@"Change tracker for ""{fileId}"" did not stop within 5 seconds.");
			}
			catch (OperationCanceledException)
			{
				// Expected — the tracker observed Cancel().
			}
		}
		// Stryker disable once Block,Statement : the disposal of the source cannot be observed
		finally
		{
			cancellation.Dispose();
		}
	}

	/// <summary>
	/// Tries to erase and delete the folder of a file, if present, with the files other programs left beside it.
	/// </summary>
	private void TryEraseDirectory(string directoryPath)
	{
		try
		{
			if (!_fileSystem
				.Directory
				.Exists(directoryPath))
			{
				return;
			}

			_fileEraser.EraseAndDeleteDirectory(directoryPath);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}

	/// <summary>
	/// Waits for the semaphore; a lock that holds nothing when the engine has been disposed meanwhile.
	/// </summary>
	private async Task<SemaphoreLock> TryLockAsync()
	{
		try
		{
			return await _semaphore
				.LockAsync()
				.ConfigureAwait(false);
		}
		// Stryker disable once Block : the block only logs and returns what an empty block returns
		catch (Exception ex)
		{
			// ObjectDisposedException — service was disposed concurrently.
			// Stryker disable once Equality,Logical : the branch only writes to the log
			if (ex is not ObjectDisposedException)
			{
				_logger.LogException(ex);
			}

			return default;
		}
	}

	/// <summary>
	/// Waits a bounded time for another process to release <paramref name="filePath" />; a failed check only goes to the
	/// log, so the folder is erased all the same.
	/// </summary>
	private async Task WaitUntilReleasedAsync(string filePath, Guid fileId)
	{
		try
		{
			// A file gone from the sandbox has no lock to wait for, but its folder may still hold files of the program.
			if (!_fileSystem
				.File
				.Exists(filePath) || !_fileLockChecker.IsLocked(filePath))
			{
				return;
			}

			_logger.LogWarning($@"File ""{fileId}"" is locked by another process, waiting it to be released.");

			const int timeout = 10;

			using CancellationTokenSource timeoutSource = new(TimeSpan.FromSeconds(timeout), _timeProvider);

			bool unlocked = await _fileLockChecker
				.WaitUntilUnlockedAsync(filePath, timeoutSource.Token)
				.ConfigureAwait(false);

			// Stryker disable once Boolean : both branches only write to the log
			if (unlocked)
			{
				_logger.LogInformation($@"File ""{fileId}"" is released.");
			}
			else
			{
				_logger.LogWarning(
					$@"File ""{fileId}"" is still locked after the {timeout}-second wait; attempting deletion anyway.");
			}
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}
	#endregion
}
