namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Tells the files of the texts of the notepad tabs from the other files of their directory.
/// </summary>
internal interface INotepadFileFilter
{
	#region Methods
	/// <summary>
	/// <c>True</c> when the file holds the text of a notepad tab: its extension is <c>.txt</c> in any case.
	/// </summary>
	bool IsNotepadFile(string fileName);
	#endregion
}
