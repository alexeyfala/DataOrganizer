using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// Opens what the content search has found in the built-in editor.
/// </summary>
public interface IMatchOpener
{
	#region Methods
	/// <summary>
	/// Shows a match of <paramref name="query" /> in the text of a file; the user is told when the file is open in the
	/// operating system, and then nothing opens.
	/// </summary>
	void Open(
		FileDto file,
		TextMatch match,
		TextQuery query);
	#endregion
}
