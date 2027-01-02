using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Extensions;
using DataOrganizer.Shared.Threading.Helpers;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Messages;
using Serilog;
using SharpHook;
using SharpHook.Data;
using System;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.GlobalHotkeys.Services;

/// <inheritdoc cref="IGlobalHookControl" />
internal sealed class GlobalHookRunner : IDisposable, IGlobalHookControl
{
	#region Properties
	/// <inheritdoc />
	public bool IsRunning => _hook.IsRunning;
	#endregion

	#region Data
	/// <summary>
	/// Time a start or a stop of the hook is waited for at most.
	/// </summary>
	private static readonly TimeSpan HookTimeout = TimeSpan.FromSeconds(1);

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="IGlobalHook" />
	private readonly IGlobalHook _hook;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="SemaphoreSlim" />
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	/// <summary>
	/// Subscriptions to the events of the hook.
	/// </summary>
	private readonly CompositeDisposable _subscriptions = [];

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// <c>True</c> when the service has already been disposed.
	/// </summary>
	private bool _isDisposed;

	/// <summary>
	/// Task of the running hook; it ends once the hook has let go of the native hook.
	/// </summary>
	private Task _runTask = Task.CompletedTask;

	/// <summary>
	/// Completes once the running hook reports itself as enabled or its run ends; <c>null</c> before the first start.
	/// </summary>
	private TaskCompletionSource? _started;
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the start of the hook and the keys it reports as released.
	/// </summary>
	public GlobalHookRunner(
		IGlobalHook hook,
		ILogger logger,
		IMessenger messenger,
		ITaskExceptionHandler exceptionHandler,
		TimeProvider timeProvider)
	{
		_exceptionHandler = exceptionHandler;

		_hook = hook;

		_logger = logger;

		_messenger = messenger;

		_timeProvider = timeProvider;

		// By default a subscription ended on another thread only posts its end to the context of the subscriber.
		IScheduler scheduler = Scheduler.Immediate;

		Observable
			.FromEventPattern<HookEventArgs>(
				x => hook.HookEnabled += x,
				// Stryker disable once Assignment : the handler only completes a start that is over by then
				x => hook.HookEnabled -= x,
				scheduler)
			.Subscribe(_ => Hook_HookEnabled())
			.DisposeWith(_subscriptions);

		Observable
			.FromEventPattern<KeyboardHookEventArgs>(
				x => hook.KeyReleased += x,
				x => hook.KeyReleased -= x,
				scheduler)
			.Subscribe(x => Hook_KeyReleased(x.EventArgs))
			.DisposeWith(_subscriptions);
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="GlobalHookBase.HookEnabled" /> event handler.
	/// </summary>
	private void Hook_HookEnabled() => _started?.TrySetResult();

	/// <summary>
	/// <see cref="GlobalHookBase.KeyReleased" /> event handler.
	/// </summary>
	private void Hook_KeyReleased(KeyboardHookEventArgs e)
	{
		_messenger.Send(new GlobalKeyReleasedMessage(
			e.RawEvent.Mask,
			e.Data.KeyCode));
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		if (Interlocked.Exchange(ref _isDisposed, true))
		{
			return;
		}

		_subscriptions.Dispose();

		_semaphore.Dispose();

		try
		{
			// The container disposes the hook again; SharpHook ignores a second disposal.
			_hook.Dispose();
		}
		catch (HookException ex)
		{
			// The native hook may already be stopped — disposal must never throw.
			_logger.LogException(ex);
		}
	}

	/// <inheritdoc />
	public async Task StartAsync()
	{
		using SemaphoreLock held = await _semaphore
			.LockAsync()
			.ConfigureAwait(false);

		try
		{
			if (IsRunning)
			{
				return;
			}

			_logger.LogInformation("Start global keyboard hook");

			// The hook reports itself as enabled on its own thread, where the wait must not go on.
			TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

			_started = started;

			// RunAsync ends its task before the hook lets go of the native hook; Run returns only after that.
			Task runTask = Task.Factory.StartNew(
				() => RunHook(started),
				CancellationToken.None,
				TaskCreationOptions.LongRunning,
				TaskScheduler.Default);

			_runTask = runTask;

			_exceptionHandler.Watch(runTask);

			// The native hook is installed asynchronously.
			bool isStarted = await WaitForAsync(started.Task).ConfigureAwait(false);

			// Stryker disable once Boolean,Block,Statement : the branch only keeps a warning out of the log
			if (isStarted)
			{
				return;
			}

			_logger.LogWarning("The global keyboard hook has not reported itself as enabled in time");
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}

	/// <inheritdoc />
	public async Task StopAsync()
	{
		using SemaphoreLock held = await _semaphore
			.LockAsync()
			.ConfigureAwait(false);

		try
		{
			// Stopping a hook that has not finished starting fails.
			if (_started is { } started)
			{
				_ = await WaitForAsync(started.Task).ConfigureAwait(false);
			}

			if (!IsRunning)
			{
				return;
			}

			_logger.LogInformation("Stop global keyboard hook");

			HookException? failure = null;

			try
			{
				_hook.Stop();
			}
			catch (HookException ex)
			{
				failure = ex;
			}

			// The native hook shuts down asynchronously.
			bool isStopped = await WaitForAsync(_runTask).ConfigureAwait(false);

			// Stryker disable once Boolean,Block,Statement,Logical,Equality : the branch only keeps a warning out of the log
			if (isStopped && failure is null)
			{
				return;
			}

			if (failure is null)
			{
				_logger.LogWarning("The global keyboard hook has not stopped in time");
			}
			else if (isStopped)
			{
				// On Windows libuiohook reports a failed stop when its hook thread ends between the two messages of the stop.
				_logger.LogInformation("The global keyboard hook has stopped though its stop reported a failure");
			}
			else
			{
				_logger.LogException(failure);
			}
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Runs the hook on the calling thread until it stops and lets go of the native hook.
	/// </summary>
	private void RunHook(TaskCompletionSource started)
	{
		try
		{
			_hook.Run(GlobalHookType.Keyboard);
		}
		finally
		{
			// A hook that fails to start never reports itself as enabled.
			started.TrySetResult();
		}
	}

	/// <summary>
	/// Waits for <paramref name="signal" /> at most <see cref="HookTimeout" />; <c>false</c> when the time runs out.
	/// </summary>
	private async Task<bool> WaitForAsync(Task signal)
	{
		// A failed run is logged where it is watched, so only the end of the signal counts here.
		await signal
			.WaitAsync(HookTimeout, _timeProvider)
			.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

		return signal.IsCompleted;
	}
	#endregion
}
