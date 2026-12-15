using DataOrganizer.Documents.Editor.Interfaces;

namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Tab of the notepad whose text is kept on the disk in a file of its own.
/// </summary>
public interface INotepadTab
{
	#region Properties
	/// <summary>
	/// Text of the tab with its encoding.
	/// </summary>
	IEncodedDocument Editor { get; }

	/// <summary>
	/// Name of the file of the text in the folder of the notepad, unique among the open tabs without regard to case.
	/// </summary>
	string FileName { get; set; }

	/// <summary>
	/// <c>True</c> while the file of the text cannot be opened or is a symbolic link: the tab is empty, is neither edited
	/// nor written back, and its file stays as it is.
	/// </summary>
	bool IsReadOnly { get; set; }

	/// <summary>
	/// Name of the tab as shown, unique among the open tabs without regard to case.
	/// </summary>
	string Name { get; set; }
	#endregion
}
