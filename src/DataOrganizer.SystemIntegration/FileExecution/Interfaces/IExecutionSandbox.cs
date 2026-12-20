using System;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Interfaces;

/// <summary>
/// Folder holding the decrypted copies of the files opened in external applications.
/// </summary>
public interface IExecutionSandbox
{
	#region Methods
	/// <summary>
	/// Overwrites the contents of the folder and deletes it, repeating the attempt while the files stay locked.
	/// </summary>
	Task EraseAsync();

	/// <summary>
	/// Returns the path of the folder holding the copy of the given file.
	/// </summary>
	string GetFileDirectoryPath(Guid fileId);
	#endregion
}
