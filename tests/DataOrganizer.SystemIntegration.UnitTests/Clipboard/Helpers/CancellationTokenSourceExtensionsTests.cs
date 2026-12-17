using AwesomeAssertions;
using DataOrganizer.SystemIntegration.Clipboard.Helpers;
using System.Threading;

namespace DataOrganizer.SystemIntegration.UnitTests.Clipboard.Helpers;

/// <summary>
/// Tests of <see cref="CancellationTokenSourceExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class CancellationTokenSourceExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="CancellationTokenSourceExtensions.CancelUnlessDisposed" />: the source is cancelled.
	/// </summary>
	[Test]
	public void CancelUnlessDisposed_Cancels_The_Source()
	{
		// Arrange
		using CancellationTokenSource source = new();

		// Act
		source.CancelUnlessDisposed();

		// Assert
		source.IsCancellationRequested
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="CancellationTokenSourceExtensions.CancelUnlessDisposed" />: a source its owner has already disposed is left
	/// without a failure.
	/// </summary>
	[Test]
	public void CancelUnlessDisposed_Leaves_A_Disposed_Source()
	{
		// Arrange
		CancellationTokenSource source = new();

		source.Dispose();

		// Act, Assert
		FluentActions.Invoking(source.CancelUnlessDisposed)
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="CancellationTokenSourceExtensions.CancelUnlessDisposed" />: with no source there is nothing to cancel.
	/// </summary>
	[Test]
	public void CancelUnlessDisposed_Leaves_No_Source()
	{
		// Arrange
		CancellationTokenSource? source = null;

		// Act, Assert
		FluentActions.Invoking(source.CancelUnlessDisposed)
			.Should()
			.NotThrow();
	}
	#endregion
}
