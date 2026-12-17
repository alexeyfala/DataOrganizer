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
public sealed class ClipboardAutoClear : IAsyncDisposable, IClipboardAutoClear
{
	#region Data
	/// <summary>
	/// Name of the clear in the log line of a hold.
	/// </summary>
	private const string ClearName = "Auto-clear";

	/// <summary>
	/// How long a sensitive payload is allowed to remain on the clipboard before being cleared.
	/// </summary>
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15.0);

	/// <inheritdoc cref="IClipboardClearRetry" />
	private readonly IClipboardClearRetry _clearRetry;

	/// <inheritdoc cref="IClipboardAccessor" />
	private readonly IClipboardAccessor _clipboard;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;

	/// <summary>
	/// Cancellation source of the countdown under way, <c>null</c> once it ended; replaced (and the previous one cancelled)
	/// on each arm.
	/// </summary>
	private CancellationTokenSource? _cts;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardAutoClear" /> class.
	/// </summary>
	public ClipboardAutoClear(
		IClipboardAccessor clipboard,
		IClipboardClearRetry clearRetry,
		ILogger logger,
		ITaskExceptionHandler exceptionHandler,
		TimeProvider timeProvider)
	{
		_clipboard = clipboard;

		_clearRetry = clearRetry;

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

		_exceptionHandler.Watch(RunAsync(next));
	}

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		// Only a countdown under way may have left a secret of this run on the clipboard.
		if (Interlocked.Exchange(ref _cts, null) is not { } running)
		{
			return;
		}

		Cancel(running);

		try
		{
			await _clearRetry
				.ClearOnceAsync(_clipboard.ContainsOwnershipMarkerAsync, ClearOnExitAsync)
				.ConfigureAwait(false);
		}
		catch (ClipboardBusyException)
		{
			// The exit cannot wait for the other program to let the clipboard go.
			_logger.LogWarning("Sensitive content stays on the clipboard after the exit: another program holds the clipboard open.");
		}
		catch (Exception ex)
		{
			// The disposal of the other services goes on.
			_logger.LogException(ex, breakInDebugger: false);
		}
	}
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
	/// Empties the clipboard once the timeout has elapsed.
	/// </summary>
	private async Task ClearAfterTimeoutAsync()
	{
		await _clipboard
			.ClearAsync()
			.ConfigureAwait(false);

		_logger.LogDebug("Auto-cleared sensitive content from the clipboard after the timeout.");
	}

	/// <summary>
	/// Empties the clipboard as the application exits before the timeout.
	/// </summary>
	private async Task ClearOnExitAsync()
	{
		await _clipboard
			.ClearAsync()
			.ConfigureAwait(false);

		_logger.LogDebug("Auto-cleared sensitive content from the clipboard on exit.");
	}

	/// <summary>
	/// Awaits the timeout and clears the clipboard while it still carries this application's sensitive content, unless the
	/// countdown was restarted or cancelled.
	/// </summary>
	private async Task RunAsync(CancellationTokenSource cancellation)
	{
		CancellationToken token = cancellation.Token;

		try
		{
			await Task
				.Delay(Timeout, _timeProvider, token)
				.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

			await _clearRetry
				.RunAsync(
					ClearName,
					_clipboard.ContainsOwnershipMarkerAsync,
					ClearAfterTimeoutAsync,
					token)
				.ConfigureAwait(false);
		}
		finally
		{
			// A countdown that ended leaves nothing for the exit to clear.
			if (Interlocked.CompareExchange(ref _cts, null, cancellation) == cancellation)
			{
				// Stryker disable once Statement : equivalent: a source without a timer frees nothing a test can see
				cancellation.Dispose();
			}
		}
	}
	#endregion
}
