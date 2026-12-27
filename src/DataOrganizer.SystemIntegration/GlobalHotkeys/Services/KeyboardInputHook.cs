using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Extensions;
using DataOrganizer.Shared.Threading.Helpers;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Helpers;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Messages;
using Serilog;
using SharpHook.Data;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.GlobalHotkeys.Services;

/// <inheritdoc cref="IKeyboardInputHook" />
internal sealed class KeyboardInputHook :
	IDisposable,
	IKeyboardInputHook,
	IRecipient<GlobalKeyReleasedMessage>
{
	#region Properties
	/// <inheritdoc />
	public bool IsRunning => _hookRunner.IsRunning;

	/// <summary>
	/// Objects whose files are searched for a typed hotkey; <c>null</c> while tracking is stopped.
	/// </summary>
	internal IEnumerable<ExplorerItemDtoBase>? Hierarchy { get; set; }
	#endregion

	#region Data
	/// <summary>
	/// Longest pause between the keys of one hotkey; a longer one starts a new hotkey.
	/// </summary>
	private static readonly TimeSpan StrokeTimeout = TimeSpan.FromSeconds(3);

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="IGlobalHookControl" />
	private readonly IGlobalHookControl _hookRunner;

	/// <inheritdoc cref="IHotkeyContentCopier" />
	private readonly IHotkeyContentCopier _hotkeyContentCopier;

	/// <summary>
	/// Stack of pressed keys.
	/// </summary>
	private readonly List<KeyStroke> _inputStack = [];

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="SemaphoreSlim" />
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	/// <inheritdoc cref="ISessionHierarchy" />
	private readonly ISessionHierarchy _sessionHierarchy;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// <c>True</c> when the service has already been disposed.
	/// </summary>
	private bool _isDisposed;

	/// <summary>
	/// Moment of the last key put on the input stack, or <c>null</c> before the first one.
	/// </summary>
	private long? _lastStrokeTimestamp;
	#endregion

	#region Constructors
	/// <summary>
	/// Registers the hook for its messages.
	/// </summary>
	public KeyboardInputHook(
		IDispatcherAccessor dispatcher,
		IGlobalHookControl hookRunner,
		IHotkeyContentCopier hotkeyContentCopier,
		ILogger logger,
		IMessenger messenger,
		ISessionHierarchy sessionHierarchy,
		ITaskExceptionHandler exceptionHandler,
		TimeProvider timeProvider)
	{
		_dispatcher = dispatcher;

		_exceptionHandler = exceptionHandler;

		_hookRunner = hookRunner;

		_hotkeyContentCopier = hotkeyContentCopier;

		_logger = logger;

		_messenger = messenger;

		_sessionHierarchy = sessionHierarchy;

		_timeProvider = timeProvider;

		messenger.RegisterAll(this);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		// Stryker disable once Block,Statement : a second pass disposes and clears what is gone already
		if (Interlocked.Exchange(ref _isDisposed, true))
		{
			return;
		}

		_semaphore.Dispose();

		_messenger.UnregisterAll(this);

		Hierarchy = null;

		_inputStack.Clear();
	}

	/// <inheritdoc />
	public void Receive(GlobalKeyReleasedMessage message)
	{
		_exceptionHandler.Watch(HandleKeyReleasedAsync(
			message.Mask,
			message.Code));
	}

	/// <inheritdoc />
	public async Task StartTrackingAsync()
	{
		using SemaphoreLock held = await _semaphore
			.LockAsync()
			.ConfigureAwait(false);

		try
		{
			_logger.LogInformation("Start global keyboard input tracking");

			await _hookRunner
				.StartAsync()
				.ConfigureAwait(false);

			if (!IsRunning)
			{
				return;
			}

			Hierarchy = _sessionHierarchy.Hierarchy;
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}

	/// <inheritdoc />
	public async Task StopTrackingAsync()
	{
		using SemaphoreLock held = await _semaphore
			.LockAsync()
			.ConfigureAwait(false);

		_logger.LogInformation("Stop global keyboard input tracking");

		Hierarchy = null;

		_inputStack.Clear();

		await _hookRunner
			.StopAsync()
			.ConfigureAwait(false);
	}

	/// <summary>
	/// Handles a released key.
	/// </summary>
	internal async Task HandleKeyReleasedAsync(EventMask rawMask, KeyCode code)
	{
		try
		{
			if (await FindTypedFileAsync(rawMask, code).ConfigureAwait(false) is not { } file)
			{
				return;
			}

			// Outside the lock: the copy may wait for a password, and neither the next keys nor a stop of the tracking waits
			// with it.
			await _hotkeyContentCopier
				.CopyAsync(file)
				.ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Adds a released key to the typed ones and returns the file whose hotkey they complete; <c>null</c> when they complete
	/// none.
	/// </summary>
	private async Task<FileDto?> FindTypedFileAsync(EventMask rawMask, KeyCode code)
	{
		using SemaphoreLock held = await _semaphore
			.LockAsync()
			.ConfigureAwait(false);

		if (Hierarchy is not { } hierarchy)
		{
			return null;
		}

		// A modifier or a lock key takes part in a hotkey only through the mask, so releasing one breaks nothing.
		if (code.IsModifierOrLock())
		{
			return null;
		}

		EventMask mask = rawMask.ToModifiers();

		// A key typed without a modifier ends the hotkey being typed.
		if (mask.IsDefault())
		{
			_inputStack.Clear();

			return null;
		}

		long timestamp = _timeProvider.GetTimestamp();

		if (_lastStrokeTimestamp is { } lastTimestamp && _timeProvider.GetElapsedTime(lastTimestamp, timestamp) > StrokeTimeout)
		{
			_inputStack.Clear();
		}

		_lastStrokeTimestamp = timestamp;

		if (_inputStack.Count == HotkeyLimits.MaxHotkeys)
		{
			_inputStack.RemoveAt(0);
		}

		_inputStack.Add(new()
		{
			Code = code,
			Mask = mask
		});

		KeyStroke[] typed = [.. _inputStack];

		// The tree is read on the UI thread that changes it, so it cannot change during the search.
		if (await _dispatcher
			.PostAsync(() => HotkeyMatcher.FindFile(hierarchy, typed))
			.ConfigureAwait(false) is not { } file)
		{
			return null;
		}

		// The keys of a hotkey that fired do not start the next one.
		_inputStack.Clear();

		return file;
	}
	#endregion
}
