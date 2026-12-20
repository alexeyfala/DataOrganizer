using System;
using System.Collections.Generic;
using System.Threading;

namespace DataOrganizer.Hierarchy.UnitTests.TestHelpers.Fakes;

/// <summary>
/// Synchronization context that keeps the posted callbacks until the test runs them.
/// </summary>
internal sealed class QueueingSynchronizationContext : SynchronizationContext
{
	#region Data
	/// <summary>
	/// Callbacks posted and not run yet, each bound to its state, in their order.
	/// </summary>
	private readonly Queue<Action> _posted = new();
	#endregion

	#region Methods
	/// <inheritdoc />
	public override void Post(SendOrPostCallback d, object? state) => _posted.Enqueue(() => d(state));

	/// <summary>
	/// Runs the callbacks posted so far, in their order.
	/// </summary>
	public void RunPosted()
	{
		while (_posted.TryDequeue(out Action? posted))
		{
			posted();
		}
	}
	#endregion
}
