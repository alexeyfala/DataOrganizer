using Avalonia.Threading;
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Waits of headless tests for work that reaches the UI thread on real time.
/// </summary>
internal static class DispatcherExtensions
{
	#region Methods
	/// <summary>
	/// Runs the jobs of <paramref name="dispatcher" /> <paramref name="repeats" /> times, pausing
	/// <paramref name="millisecondsDelay" /> after each run, as a pause for work that would come on real time.
	/// </summary>
	public static async ValueTask RunJobsForAsync(
		this Dispatcher dispatcher,
		int repeats,
		int millisecondsDelay = 10)
	{
		for (int i = 0; i < repeats; i++)
		{
			dispatcher.RunJobs();

			// A plain await comes back to the UI thread, where the jobs run.
			await Task.Delay(TimeSpan.FromMilliseconds(millisecondsDelay), TimeProvider.System);
		}
	}

	/// <summary>
	/// Runs the jobs of <paramref name="dispatcher" /> until <paramref name="condition" /> holds, pausing
	/// <paramref name="millisecondsDelay" /> between the runs.
	/// </summary>
	/// <exception cref="TimeoutException">The condition did not hold after <paramref name="maxRepeats" /> pauses.</exception>
	public static async ValueTask RunJobsUntilAsync(
		this Dispatcher dispatcher,
		Func<bool> condition,
		int millisecondsDelay = 10,
		int maxRepeats = 300,
		[CallerArgumentExpression(nameof(condition))] string? conditionText = null)
	{
		for (int i = 0; ; i++)
		{
			dispatcher.RunJobs();

			if (condition())
			{
				return;
			}

			if (i == maxRepeats)
			{
				throw new TimeoutException($"The condition '{conditionText}' did not hold within {millisecondsDelay * maxRepeats} ms.");
			}

			// A plain await comes back to the UI thread, where the jobs run.
			await Task.Delay(TimeSpan.FromMilliseconds(millisecondsDelay), TimeProvider.System);
		}
	}
	#endregion
}
