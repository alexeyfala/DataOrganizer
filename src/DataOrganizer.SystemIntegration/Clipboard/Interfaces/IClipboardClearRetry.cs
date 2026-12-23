using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Clears the system clipboard inside the clipboard gate while a condition holds, trying again while another program holds
/// the clipboard open.
/// </summary>
internal interface IClipboardClearRetry
{
	#region Methods
	/// <summary>
	/// Runs <paramref name="clearAsync" /> once, inside the gate, if <paramref name="isDueAsync" /> answers <c>true</c>; a
	/// clipboard another program holds open throws <see cref="ClipboardBusyException" />.
	/// </summary>
	Task ClearOnceAsync(Func<Task<bool>> isDueAsync, Func<Task> clearAsync);

	/// <summary>
	/// Repeats <see cref="ClearOnceAsync" /> each second while another program holds the clipboard open, until a try goes
	/// through or <paramref name="token" /> is cancelled; one debug line per hold names the postponed
	/// <paramref name="clearName" />.
	/// </summary>
	Task RunAsync(
		string clearName,
		Func<Task<bool>> isDueAsync,
		Func<Task> clearAsync,
		CancellationToken token);
	#endregion
}
