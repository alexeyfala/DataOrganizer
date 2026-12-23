using DataOrganizer.Hierarchy.Dto;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Interfaces;

/// <summary>
/// Files the operating system runs for the work session: their list and the ways to close them.
/// </summary>
public interface IExecutingFiles
{
	#region Properties
	/// <summary>
	/// Files executing in the operating system, in the order they started.
	/// </summary>
	ReadOnlyObservableCollection<FileDto> Files { get; }
	#endregion

	#region Methods
	/// <summary>
	/// Closes a file executing in the operating system.
	/// </summary>
	void Close(FileDto file);

	/// <summary>
	/// Closes every file the operating system runs and waits for it, leaving the list and the marks as they are.
	/// </summary>
	Task CloseAllAsync();
	#endregion
}
