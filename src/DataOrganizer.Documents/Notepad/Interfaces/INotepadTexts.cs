namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Keeps the texts of the notepad tabs on the disk: reads them and writes each changed one back once typing pauses.
/// </summary>
public interface INotepadTexts
{
	#region Methods
	/// <summary>
	/// Erases the text of a closed tab from the disk; a text that cannot be read stays as it is.
	/// </summary>
	void Erase(INotepadTab tab);

	/// <summary>
	/// Shows the encoding of a new tab, which has nothing on the disk to read, writes its empty text at once, so the tab
	/// has its file, and writes the text again after each pause in typing.
	/// </summary>
	void Follow(INotepadTab tab);

	/// <summary>
	/// Stops writing the text of a closed tab and drops a write that waits for a pause in typing.
	/// </summary>
	void Forget(INotepadTab tab);

	/// <summary>
	/// Reads the text of a tab from the disk, bytes that are no text in ISO-8859-1, shows its encoding and writes it back
	/// after each pause in typing, into the file the tab is named after; a file that cannot be opened or is a symbolic link
	/// leaves the tab empty and read-only until it is read again.
	/// </summary>
	void Load(INotepadTab tab);

	/// <summary>
	/// Gives a tab another name together with the file of its text; when the file cannot be renamed, the tab keeps its
	/// name and the user is told.
	/// </summary>
	void Rename(INotepadTab tab, string name);

	/// <summary>
	/// Writes the texts that still wait for a pause in typing.
	/// </summary>
	void WritePending();
	#endregion
}
