using System;
using System.Threading;

namespace DataOrganizer.SystemIntegration.Clipboard.Helpers;

/// <summary>
/// Cancels a cancellation source that its owner may have disposed already.
/// </summary>
internal static class CancellationTokenSourceExtensions
{
	#region Methods
	/// <summary>
	/// Cancels <paramref name="source" />, if any; a source already disposed is left as it is.
	/// </summary>
	public static void CancelUnlessDisposed(this CancellationTokenSource? source)
	{
		try
		{
			source?.Cancel();
		}
		catch (ObjectDisposedException)
		{
			// Already disposed by its owner — nothing to cancel.
		}
	}
	#endregion
}
