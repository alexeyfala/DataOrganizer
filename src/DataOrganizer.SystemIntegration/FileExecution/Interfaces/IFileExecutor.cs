using DataOrganizer.SystemIntegration.FileExecution.Dto;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Interfaces;

/// <summary>
/// Runs files in the operating system for the work session.
/// </summary>
internal interface IFileExecutor
{
	#region Methods
	/// <summary>
	/// Runs a file in the operating system; <c>false</c> when it does not run.
	/// </summary>
	Task<bool> ExecuteAsync(ExecuteFileParameters parameters);

	/// <summary>
	/// <c>True</c> when the operating system already runs the file.
	/// </summary>
	bool IsExecuting(Guid id);
	#endregion
}
