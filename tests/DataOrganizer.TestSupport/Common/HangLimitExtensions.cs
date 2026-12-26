using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace DataOrganizer.TestSupport.Common;

/// <summary>
/// Waits of tests with a limit, so that a task that never ends fails its test instead of hanging the run.
/// </summary>
public static class HangLimitExtensions
{
	#region Data
	/// <summary>
	/// Time a wait lasts at most: far longer than any task of a test takes, as a slow task must not fail.
	/// </summary>
	private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5.0);
	#endregion

	#region Methods
	/// <summary>
	/// Waits until <paramref name="task" /> ends, on the system clock unless <paramref name="timeProvider" /> is given.
	/// </summary>
	/// <exception cref="TimeoutException">The task did not end within the limit.</exception>
	public static async Task WithHangLimitAsync(
		this Task task,
		TimeProvider? timeProvider = null,
		[CallerArgumentExpression(nameof(task))] string? taskText = null)
	{
		try
		{
			await task
				.WaitAsync(Limit, timeProvider ?? TimeProvider.System)
				.ConfigureAwait(false);
		}
		catch (TimeoutException) when (!task.IsCompleted)
		{
			throw new TimeoutException($"The task '{taskText}' did not end within {Limit.TotalSeconds} s.");
		}
	}

	/// <inheritdoc cref="WithHangLimitAsync(Task, TimeProvider?, string?)" />
	public static async Task<T> WithHangLimitAsync<T>(
		this Task<T> task,
		TimeProvider? timeProvider = null,
		[CallerArgumentExpression(nameof(task))] string? taskText = null)
	{
		await ((Task)task)
			.WithHangLimitAsync(timeProvider, taskText)
			.ConfigureAwait(false);

		return await task.ConfigureAwait(false);
	}
	#endregion
}
