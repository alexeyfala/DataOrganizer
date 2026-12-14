using System.Collections.Generic;

namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Rules of the names of the notepad tabs, each of which is the name of the file of the tab's text.
/// </summary>
public interface INotepadFileNames
{
	#region Methods
	/// <summary>
	/// Returns the error of a name entered for a tab whose other tabs have <paramref name="otherNames" />; <c>null</c>
	/// when the name is accepted.
	/// </summary>
	string? FindNameError(string name, IEnumerable<string> otherNames);

	/// <summary>
	/// Returns the name of the file of the text of a tab.
	/// </summary>
	string GetFileName(string name);

	/// <summary>
	/// Returns the names of the tabs of the notepad files, in their order, as their files are to be named: without the
	/// extension and the white space at the edges, a new name for an empty one, « (2)» for one another file has.
	/// </summary>
	string[] GetNames(IReadOnlyList<string> fileNames);

	/// <summary>
	/// Returns the name of a new tab, with the smallest number that no name of <paramref name="takenNames" /> has.
	/// </summary>
	string GetNewName(IEnumerable<string> takenNames);

	/// <summary>
	/// <c>True</c> when the file holds the text of a notepad tab: its extension is <c>.txt</c> in any case.
	/// </summary>
	bool IsNotepadFile(string fileName);
	#endregion
}
