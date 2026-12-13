using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.SelfTests;

/// <summary>
/// Tests of <see cref="FakeTimeProviderExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class FakeTimeProviderExtensionsTests
{
	#region Methods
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
	#endregion
}
