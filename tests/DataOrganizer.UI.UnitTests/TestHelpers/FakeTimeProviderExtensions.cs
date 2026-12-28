using Avalonia.Threading;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Steps of a fake clock in headless tests, each followed by the jobs of the UI thread, and timers on that clock.
/// </summary>
internal static class FakeTimeProviderExtensions
{
	#region Data
	/// <summary>
	/// Step of the clock: a frame, as long as a step of a smooth scroll.
	/// </summary>
	private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16.0);

	/// <summary>
	/// Time a wait for a condition lasts at most.
	/// </summary>
	private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5.0);
	#endregion

	#region Methods
	/// <summary>
	/// Runs <paramref name="tick" /> each <paramref name="interval" /> until it returns <c>false</c>; disposing the result
	/// stops it.
	/// </summary>
	public static IDisposable Run(
		this TimeProvider time,
		Func<bool> tick,
		TimeSpan interval)
	{
		ITimer? timer = null;

		// The callback refers to the timer: the fake clock drops a timer that nothing refers to once it is collected.
		timer = time.CreateTimer(
			_ =>
			{
				if (!tick())
				{
					timer?.Dispose();
				}
			},
			null,
			interval,
			interval);

		return timer;
	}

	/// <summary>
	/// Runs the jobs of the UI thread, then moves <paramref name="time" /> on by <paramref name="span" /> a frame at a
	/// time, running the jobs after each frame.
	/// </summary>
	public static void RunJobsFor(this FakeTimeProvider time, TimeSpan span)
	{
		Dispatcher
			.UIThread
			.RunJobs();

		for (TimeSpan passed = TimeSpan.Zero; passed < span; passed += Frame)
		{
			time.Advance(Frame);

			Dispatcher
				.UIThread
				.RunJobs();
		}
	}

	/// <summary>
	/// Runs the jobs of the UI thread and moves <paramref name="time" /> on a frame at a time, running the jobs after each
	/// frame, until <paramref name="condition" /> holds.
	/// </summary>
	/// <exception cref="TimeoutException">The condition did not hold within the longest wait of the fake clock.</exception>
	public static void RunJobsUntil(
		this FakeTimeProvider time,
		Func<bool> condition,
		[CallerArgumentExpression(nameof(condition))] string? conditionText = null)
	{
		Dispatcher
			.UIThread
			.RunJobs();

		for (TimeSpan passed = TimeSpan.Zero; !condition(); passed += Frame)
		{
			if (passed >= MaxWait)
			{
				throw new TimeoutException($"The condition '{conditionText}' did not hold within {MaxWait.TotalSeconds} s of the fake clock.");
			}

			time.Advance(Frame);

			Dispatcher
				.UIThread
				.RunJobs();
		}
	}

	/// <summary>
	/// Runs <paramref name="action" /> once after <paramref name="delay" />; disposing the result cancels it.
	/// </summary>
	public static IDisposable RunOnce(
		this TimeProvider time,
		Action action,
		TimeSpan delay)
	{
		ITimer? timer = null;

		// The callback refers to the timer: the fake clock drops a timer that nothing refers to once it is collected.
		timer = time.CreateTimer(
			_ =>
			{
				action();

				timer?.Dispose();
			},
			null,
			delay,
			Timeout.InfiniteTimeSpan);

		return timer;
	}
	#endregion
}
