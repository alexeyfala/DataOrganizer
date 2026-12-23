using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Hierarchy.Dto;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.FileContents.Interfaces;

/// <summary>
/// Reads the text of a file as <see cref="IFileTextReader" /> does, but never asks for a password.
/// </summary>
internal interface IUnlockedFileTextReader
{
	#region Methods
	/// <summary>
	/// Reads the text of a file; the contents under a locked keeper stay closed.
	/// </summary>
	Task<FileTextReading> ReadUnlockedAsync(FileDto file);
	#endregion
}
