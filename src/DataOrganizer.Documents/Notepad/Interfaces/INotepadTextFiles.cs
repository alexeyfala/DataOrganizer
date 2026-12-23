namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Reads and changes the files of the texts of the notepad tabs, each of which is named after its tab.
/// </summary>
internal interface INotepadTextFiles
{
	#region Methods
	/// <summary>
	/// Erases the file of the text of a tab from the disk; a symbolic link stays as it is.
	/// </summary>
	void Erase(string fileName);

	/// <summary>
	/// Tells whether the file of the text of a tab is a symbolic link, which the notepad neither reads, writes nor erases;
	/// <c>false</c> when that cannot be found out.
	/// </summary>
	bool IsLink(string fileName);

	/// <summary>
	/// Returns the bytes of the text of a tab: empty when the tab has no file, <c>null</c> when the file cannot be read.
	/// </summary>
	byte[]? Read(string fileName);

	/// <summary>
	/// Gives the file of the text of a tab another name; <c>false</c> when the file cannot be renamed.
	/// </summary>
	bool Rename(string fileName, string newFileName);

	/// <summary>
	/// Puts the bytes of the text of a tab in place of its file, a read-only or hidden one too, which then is neither;
	/// <c>false</c> when they cannot be written.
	/// </summary>
	bool Write(string fileName, byte[] contents);
	#endregion
}
