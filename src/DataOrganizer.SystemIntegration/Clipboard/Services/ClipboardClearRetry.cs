using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using Serilog;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.Clipboard.Services;

/// <inheritdoc cref="IClipboardClearRetry" />
internal sealed class ClipboardClearRetry : IClipboardClearRetry
{
	#region Data
	/// <summary>
	/// Pause before the next try of a clear that met a clipboard another program holds open.
	/// </summary>
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1.0);

	/// <inheritdoc cref="IClipboardGate" />
	private readonly IClipboardGate _gate;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardClearRetry" /> class.
	/// </summary>
	public ClipboardClearRetry(
		IClipboardGate gate,
		ILogger logger,
		TimeProvider timeProvider)
	{
		_gate = gate;

		_logger = logger;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task ClearOnceAsync(Func<Task<bool>> isDueAsync, Func<Task> clearAsync)
	{
		await _gate
			.WaitAsync()
			.ConfigureAwait(false);

		try
		{
			if (!await isDueAsync().ConfigureAwait(false))
			{
				return;
			}

			await clearAsync().ConfigureAwait(false);
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <inheritdoc />
	public async Task RunAsync(
		string clearName,
		Func<Task<bool>> isDueAsync,
		Func<Task> clearAsync,
		CancellationToken token)
	{
		bool isHoldLogged = false;

		while (!token.IsCancellationRequested)
		{
			try
			{
				await ClearOnceAsync(isDueAsync, clearAsync).ConfigureAwait(false);

				return;
			}
			catch (ClipboardBusyException)
			{
				// The content stays on the clipboard until the other program lets it go.
				if (!isHoldLogged)
				{
					isHoldLogged = true;

					_logger.LogDebug($"{clearName} postponed: another program holds the clipboard open.");
				}
			}

			await Task
				.Delay(RetryDelay, _timeProvider, token)
				.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
		}
	}
	#endregion
}
