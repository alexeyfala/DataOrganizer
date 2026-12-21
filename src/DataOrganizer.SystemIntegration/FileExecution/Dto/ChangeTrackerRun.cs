using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Dto;

/// <summary>
/// Change tracker of a running file.
/// </summary>
/// <param name="Cancellation">Source that stops the tracker.</param>
/// <param name="TrackerTask">Task of the tracker; a completed one for a file that is not tracked.</param>
internal sealed record ChangeTrackerRun(CancellationTokenSource Cancellation, Task TrackerTask);
