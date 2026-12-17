using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using Serilog;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.Clipboard.Services;

/// <inheritdoc cref="IClipboardAutoClear" />
public sealed class ClipboardAutoClear : IClipboardAutoClear, IDisposable
{
	#region Data
	/// <summary>
	/// Pause before the next try of a clear that met a clipboard another program holds open.
	/// </summary>
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1.0);

	/// <summary>
	/// How long a sensitive payload is allowed to remain on the clipboard before being cleared.
	/// </summary>
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15.0);

	/// <inheritdoc cref="IClipboardAccessor" />
	private readonly IClipboardAccessor _clipboard;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="IClipboardGate" />
	private readonly IClipboardGate _gate;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// Cancellation source for the current countdown; replaced (and the previous one cancelled) on each arm.
	/// </summary>
	private CancellationTokenSource? _cts;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardAutoClear" /> class.
	/// </summary>
	public ClipboardAutoClear(
		IClipboardAccessor clipboard,
		IClipboardGate gate,
		ILogger logger,
		ITaskExceptionHandler exceptionHandler,
		TimeProvider timeProvider)
	{
		_clipboard = clipboard;

		_gate = gate;

		_logger = logger;

		_exceptionHandler = exceptionHandler;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Arm()
	{
		CancellationTokenSource next = new();

		// Restart the window: cancel and drop the previous countdown, if any.
		CancellationTokenSource? previous = Interlocked.Exchange(ref _cts, next);

		Cancel(previous);

		_exceptionHandler.Watch(RunAsync(next.Token));
	}

	/// <inheritdoc />
	public void Dispose() => Cancel(Interlocked.Exchange(ref _cts, null));
	#endregion

	#region Helpers
	/// <summary>
	/// Cancels and disposes <paramref name="cancellation" />, tolerating an already-disposed source.
	/// </summary>
	private static void Cancel(CancellationTokenSource? cancellation)
	{
		if (cancellation is null)
		{
			return;
		}

		try
		{
			cancellation.Cancel();
		}
		catch (ObjectDisposedException)
		{
			// Already disposed by a concurrent arm — nothing to do.
		}

		// Stryker disable once Statement : equivalent: a source without a timer frees nothing a test can see
		cancellation.Dispose();
	}

	/// <summary>
	/// Clears the system clipboard if it still carries this application's sensitive content.
	/// </summary>
	private async Task ClearIfStillOwnedAsync()
	{
		await _gate
			.WaitAsync()
			.ConfigureAwait(false);

		try
		{
			// Something else was copied since — leave the current content alone.
			if (!await _clipboard.ContainsOwnershipMarkerAsync().ConfigureAwait(false))
			{
				return;
			}

			await _clipboard
				.ClearAsync()
				.ConfigureAwait(false);

			_logger.LogDebug("Auto-cleared sensitive content from the clipboard after the timeout.");
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>
	/// Awaits the timeout and clears the clipboard unless the countdown was restarted or cancelled; a clipboard another
	/// program holds open is tried again until the clear is done.
	/// </summary>
	private async Task RunAsync(CancellationToken token)
	{
		await Task
			.Delay(Timeout, _timeProvider, token)
			.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

		bool isHoldLogged = false;

		while (!token.IsCancellationRequested)
		{
			try
			{
				await ClearIfStillOwnedAsync().ConfigureAwait(false);

				return;
			}
			catch (ClipboardBusyException)
			{
				// The secret stays on the clipboard until the other program lets it go.
				if (!isHoldLogged)
				{
					isHoldLogged = true;

					_logger.LogDebug("Auto-clear postponed: another program holds the clipboard open.");
				}
			}

			await Task
				.Delay(RetryDelay, _timeProvider, token)
				.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
		}
	}
	#endregion
}
