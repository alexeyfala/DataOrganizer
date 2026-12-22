using DataOrganizer.Shared.Extensions;
using System;
using System.Threading;

namespace DataOrganizer.Security.Helpers;

/// <summary>
/// A fixed-size byte buffer for key material: never relocated by the GC and wiped on disposal.
/// </summary>
public sealed class PinnedBuffer : IDisposable
{
	#region Properties
	/// <summary>
	/// Number of bytes the buffer holds.
	/// </summary>
	internal int Length => _buffer.Length;
	#endregion

	#region Data
	/// <summary>
	/// Pinned storage of the key material.
	/// </summary>
	private readonly byte[] _buffer;

	/// <summary>
	/// <c>True</c> when the buffer has already been disposed.
	/// </summary>
	private bool _isDisposed;
	#endregion

	#region Constructors
	/// <summary>
	/// Creates a zero-filled buffer of the given length.
	/// </summary>
	internal PinnedBuffer(int length)
	{
		// Pinned object heap: the array never moves, so a compacting GC cannot leave a copy behind.
		// Stryker disable once Boolean : whether the array may move is invisible to a test
		_buffer = GC.AllocateArray<byte>(length, pinned: true);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		// Stryker disable once Block,Statement : a second wipe of a wiped buffer changes nothing
		if (Interlocked.Exchange(ref _isDisposed, true))
		{
			return;
		}

		_buffer
			.AsSpan()
			.ZeroMemory();
	}

	/// <summary>
	/// Read-only view over the contents.
	/// </summary>
	/// <exception cref="ObjectDisposedException">The buffer has been disposed.</exception>
	internal ReadOnlySpan<byte> AsReadOnlySpan()
	{
		ObjectDisposedException.ThrowIf(_isDisposed, this);

		return _buffer.AsSpan();
	}

	/// <summary>
	/// Writable view over the contents.
	/// </summary>
	/// <exception cref="ObjectDisposedException">The buffer has been disposed.</exception>
	internal Span<byte> AsSpan()
	{
		ObjectDisposedException.ThrowIf(_isDisposed, this);

		return _buffer.AsSpan();
	}
	#endregion
}
