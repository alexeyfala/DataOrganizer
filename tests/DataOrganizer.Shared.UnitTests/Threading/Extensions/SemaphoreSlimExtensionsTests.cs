using AwesomeAssertions;
using DataOrganizer.Shared.Threading.Extensions;
using DataOrganizer.Shared.Threading.Helpers;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.UnitTests.Threading.Extensions;

/// <summary>
/// Tests of <see cref="SemaphoreSlimExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class SemaphoreSlimExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="SemaphoreSlimExtensions.LockAsync" />: holds the semaphore until the lock is disposed.
	/// </summary>
	[Test]
	public async Task LockAsync_Holds_The_Semaphore_Until_The_Lock_Is_Disposed()
	{
		// Arrange
		using SemaphoreSlim semaphore = new(1, 1);

		// Act
		SemaphoreLock sut = await semaphore.LockAsync();

		int heldCount = semaphore.CurrentCount;

		sut.Dispose();

		// Assert
		heldCount
			.Should()
			.Be(0);

		semaphore.CurrentCount
			.Should()
			.Be(1);
	}
	#endregion
}
