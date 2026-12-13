using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.SelfTests;

/// <summary>
/// Tests of <see cref="DispatcherExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class DispatcherExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="DispatcherExtensions.RunJobsForAsync" />: the jobs posted to the UI thread run at once, before the first
	/// pause.
	/// </summary>
	[AvaloniaTest]
	public async Task RunJobsForAsync_Runs_The_Posted_Jobs_At_Once()
	{
		// Arrange
		bool isRun = false;

		Dispatcher
			.UIThread
			.Post(() => isRun = true);

		// Act
		ValueTask running = Dispatcher
			.UIThread
			.RunJobsForAsync(repeats: 1);

		bool isRunAtOnce = isRun;

		await running;

		// Assert
		isRunAtOnce
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DispatcherExtensions.RunJobsUntilAsync" />: the condition is checked no more after it first holds.
	/// </summary>
	[AvaloniaTest]
	public async Task RunJobsUntilAsync_Returns_As_Soon_As_The_Condition_Holds()
	{
		// Arrange
		int checks = 0;

		bool IsThirdCheck() => ++checks >= 3;

		// Act
		await Dispatcher
			.UIThread
			.RunJobsUntilAsync(IsThirdCheck);

		// Assert
		checks
			.Should()
			.Be(3);
	}

	/// <summary>
	/// <see cref="DispatcherExtensions.RunJobsUntilAsync" />: a condition that never holds fails the wait after the last
	/// pause, with the text of the condition.
	/// </summary>
	[AvaloniaTest]
	public async Task RunJobsUntilAsync_Throws_TimeoutException_When_The_Wait_Runs_Out()
	{
		// Arrange
		TaskCompletionSource ready = new();

		// Act
		Func<Task> act = async () => await Dispatcher
			.UIThread
			.RunJobsUntilAsync(() => ready.Task.IsCompleted, maxRepeats: 2);

		// Assert
		await act
			.Should()
			.ThrowExactlyAsync<TimeoutException>()
			.WithMessage("*'() => ready.Task.IsCompleted'*");
	}
	#endregion
}
