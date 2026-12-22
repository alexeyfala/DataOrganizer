using System;

namespace DataOrganizer.SystemIntegration.FileExecution.Interfaces;

/// <summary>
/// Tells where the execution sandbox keeps the copies of the files.
/// </summary>
internal interface ISandboxPaths
{
	#region Methods
	/// <summary>
	/// Returns the path of the folder holding the copy of the given file.
	/// </summary>
	string GetFileDirectoryPath(Guid fileId);
	#endregion
}
