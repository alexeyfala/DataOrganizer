using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using System;
using System.Threading;

namespace DataOrganizer.Documents.Editor.Services;

/// <inheritdoc cref="ITypingPause" />
internal sealed class TypingPause : ITypingPause
{
	#region Data
	/// <summary>
	/// Pause in typing after which the action runs.
	/// </summary>
	internal static readonly TimeSpan Delay = TimeSpan.FromSeconds(0.5);

	/// <summary>
	/// Work that waits for the pause.
	/// </summary>
	private readonly Action _action;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <summary>
	/// Counts the pause from the latest change.
	/// </summary>
	private readonly ITimer _timer;

	/// <summary>
	/// Whether the action waits for the pause.
	/// </summary>
	private bool _isPending;
	#endregion

	#region Constructors
	/// <summary>
	/// Creates the timer that runs <paramref name="action" /> on the UI thread after a pause in typing.
	/// </summary>
	public TypingPause(
		Action action,
		IDispatcherAccessor dispatcher,
		TimeProvider timeProvider)
	{
		_action = action;

		_dispatcher = dispatcher;

		_timer = timeProvider.CreateTimer(
			_ => _dispatcher.Post(RunPending),
			null,
			Timeout.InfiniteTimeSpan,
			Timeout.InfiniteTimeSpan);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		_isPending = false;

		_timer.Dispose();
	}

	/// <inheritdoc />
	public void Restart()
	{
		_isPending = true;

		_timer.Change(Delay, Timeout.InfiniteTimeSpan);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Runs the action unless it has run or been dropped since the pause ended.
	/// </summary>
	private void RunPending()
	{
		if (!_isPending)
		{
			return;
		}

		_isPending = false;

		_action();
	}
	#endregion
}
