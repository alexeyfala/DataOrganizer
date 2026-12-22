using AwesomeAssertions;
using DataOrganizer.Security.Helpers;
using System;
using System.Linq;

namespace DataOrganizer.Security.UnitTests.Helpers;

/// <summary>
/// Tests of <see cref="PinnedBuffer" /> type.
/// </summary>
[TestFixture]
internal sealed class PinnedBufferTests
{
	#region Methods
	/// <summary>
	/// <see cref="PinnedBuffer.AsReadOnlySpan" />: a disposed buffer hands out no view of its zeros.
	/// </summary>
	[Test]
	public void AsReadOnlySpan_Throws_After_Dispose()
	{
		// Arrange
		PinnedBuffer sut = new(16);

		sut.Dispose();

		// Act
		Action act = () => sut.AsReadOnlySpan();

		// Assert
		act
			.Should()
			.Throw<ObjectDisposedException>();
	}

	/// <summary>
	/// <see cref="PinnedBuffer.AsSpan" /> + <see cref="PinnedBuffer.AsReadOnlySpan" />: data written through the span round-trips when read back through the read-only span.
	/// </summary>
	[Test]
	public void AsSpan_Allows_Writing_And_Reading_Through_AsReadOnlySpan()
	{
		// Arrange
		byte[] expected = CreatePattern(32);

		using PinnedBuffer sut = new(expected.Length);

		// Act
		expected.CopyTo(sut.AsSpan());

		ReadOnlySpan<byte> roundTrip = sut.AsReadOnlySpan();

		// Assert
		roundTrip
			.ToArray()
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="PinnedBuffer.AsSpan" />: a disposed buffer hands out no view of its zeros.
	/// </summary>
	[Test]
	public void AsSpan_Throws_After_Dispose()
	{
		// Arrange
		PinnedBuffer sut = new(16);

		sut.Dispose();

		// Act
		Action act = () => sut.AsSpan();

		// Assert
		act
			.Should()
			.Throw<ObjectDisposedException>();
	}

	/// <summary>
	/// <see cref="PinnedBuffer.Dispose" />: disposing zeroes the underlying buffer.
	/// </summary>
	[Test]
	public void Dispose_Zeroes_The_Buffer()
	{
		// Arrange
		PinnedBuffer sut = new(16);

		CreatePattern(16).CopyTo(sut.AsSpan());

		// The view is taken before the disposal, after which none is handed out.
		ReadOnlySpan<byte> view = sut.AsReadOnlySpan();

		view
			.ToArray()
			.Should()
			.NotContain(0);

		// Act
		sut.Dispose();

		// Assert
		view
			.ToArray()
			.Should()
			.OnlyContain(b => b == 0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds a deterministic buffer free of zero bytes, so wiping is observable.
	/// </summary>
	private static byte[] CreatePattern(int length)
	{
		return [.. Enumerable
			.Range(1, length)
			.Select(value => (byte)value)];
	}
	#endregion
}
