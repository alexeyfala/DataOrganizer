using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.SelfTests;

/// <summary>
/// Tests of <see cref="FakeTimeProviderExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class FakeTimeProviderExtensionsTests
{
	#region Data
	/// <summary>
	/// Delay and interval of the timers.
	/// </summary>
	private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="FakeTimeProviderExtensions.Run" />: no tick comes after the one that returned <c>false</c>.
	/// </summary>
	[Test]
	public void Run_Stops_Once_A_Tick_Returns_False()
	{
		// Arrange
		FakeTimeProvider time = new();

		int ticks = 0;

		_ = time.Run(
			() => ++ticks < 2,
			Interval);

		// Act
		time.Advance(Interval * 4);

		// Assert
		ticks
			.Should()
			.Be(2);
	}

	/// <summary>
	/// <see cref="FakeTimeProviderExtensions.Run" />: a timer whose result nobody keeps ticks on after a garbage collection.
	/// </summary>
	[Test]
	public void Run_Ticks_After_A_Garbage_Collection()
	{
		// Arrange
		FakeTimeProvider time = new();

		int ticks = 0;

		DropResult(() => time.Run(() => ++ticks > 0, Interval));

		// Act
		CollectGarbage();

		time.Advance(Interval);

		CollectGarbage();

		time.Advance(Interval);

		// Assert
		ticks
			.Should()
			.Be(2);
	}

	/// <summary>
	/// <see cref="FakeTimeProviderExtensions.RunJobsUntil" />: the clock stops at the frame on which the condition first
	/// holds.
	/// </summary>
	[AvaloniaTest]
	public void RunJobsUntil_Returns_As_Soon_As_The_Condition_Holds()
	{
		// Arrange
		FakeTimeProvider time = new();

		DateTimeOffset due = time.GetUtcNow() + TimeSpan.FromMilliseconds(100.0);

		DateTimeOffset? heldAt = null;

		bool IsDue()
		{
			if (time.GetUtcNow() < due)
			{
				return false;
			}

			heldAt ??= time.GetUtcNow();

			return true;
		}

		// Act
		time.RunJobsUntil(IsDue);

		// Assert
		time.GetUtcNow()
			.Should()
			.Be(heldAt);
	}

	/// <summary>
	/// <see cref="FakeTimeProviderExtensions.RunJobsUntil" />: a condition that never holds fails the wait after 5 s of
	/// the fake clock, with the text of the condition.
	/// </summary>
	[AvaloniaTest]
	public void RunJobsUntil_Throws_TimeoutException_When_The_Wait_Runs_Out()
	{
		// Arrange
		FakeTimeProvider time = new();

		DateTimeOffset start = time.GetUtcNow();

		TaskCompletionSource ready = new();

		// Act
		Action act = () => time.RunJobsUntil(() => ready.Task.IsCompleted);

		// Assert
		act
			.Should()
			.ThrowExactly<TimeoutException>()
			.WithMessage("*'() => ready.Task.IsCompleted'*");

		time.GetUtcNow()
			.Should()
			.BeOnOrAfter(start + TimeSpan.FromSeconds(5.0));
	}

	/// <summary>
	/// <see cref="FakeTimeProviderExtensions.RunOnce" />: a timer whose result nobody keeps fires once after a garbage
	/// collection.
	/// </summary>
	[Test]
	public void RunOnce_Fires_After_A_Garbage_Collection()
	{
		// Arrange
		FakeTimeProvider time = new();

		int calls = 0;

		DropResult(() => time.RunOnce(() => calls++, Interval));

		// Act
		CollectGarbage();

		time.Advance(Interval * 2);

		// Assert
		calls
			.Should()
			.Be(1);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Collects what nothing refers to, objects with a finalizer included.
	/// </summary>
	private static void CollectGarbage()
	{
		GC.Collect();

		GC.WaitForPendingFinalizers();

		GC.Collect();
	}

	/// <summary>
	/// Calls <paramref name="start" /> in a frame of its own, so that nothing keeps its result alive after the call.
	/// </summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void DropResult(Func<IDisposable> start)
	{
		_ = start();
	}
	#endregion
}
