using AwesomeAssertions;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.UnitTests.SelfTests;

/// <summary>
/// Tests of <see cref="HangLimitExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class HangLimitExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="HangLimitExtensions.WithHangLimitAsync(Task, TimeProvider?, string?)" />: a timeout the task itself fails
	/// with is not taken for the end of the limit.
	/// </summary>
	[Test]
	public async Task WithHangLimitAsync_Passes_On_The_Timeout_Of_The_Task()
	{
		// Arrange
		Task failed = Task.FromException(new TimeoutException("own"));

		// Act
		Func<Task> wait = () => failed.WithHangLimitAsync();

		// Assert
		await wait
			.Should()
			.ThrowExactlyAsync<TimeoutException>()
			.WithMessage("own");
	}

	/// <summary>
	/// <see cref="HangLimitExtensions.WithHangLimitAsync{T}(Task{T}, TimeProvider?, string?)" />: a task that ends in time
	/// gives its result.
	/// </summary>
	[Test]
	public async Task WithHangLimitAsync_Returns_The_Result_Of_The_Task()
	{
		// Arrange
		Task<string> ended = Task.FromResult("a");

		// Act
		string actual = await ended.WithHangLimitAsync();

		// Assert
		actual
			.Should()
			.Be("a");
	}

	/// <summary>
	/// <see cref="HangLimitExtensions.WithHangLimitAsync(Task, TimeProvider?, string?)" />: a task that never ends fails the
	/// wait after 5 s, with the text of the task.
	/// </summary>
	[Test]
	public async Task WithHangLimitAsync_Throws_TimeoutException_When_The_Limit_Runs_Out()
	{
		// Arrange
		FakeTimeProvider time = new();

		TaskCompletionSource endless = new();

		// Act
		Task waiting = endless.Task.WithHangLimitAsync(time);

		await Task.Run(() => time.Advance(TimeSpan.FromSeconds(5.0)));

		// Assert
		waiting.IsCompleted
			.Should()
			.BeTrue();

		await FluentActions.Awaiting(() => waiting)
			.Should()
			.ThrowExactlyAsync<TimeoutException>()
			.WithMessage("*'endless.Task'*");
	}
	#endregion
}
