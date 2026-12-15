using DataOrganizer.Documents.Notepad.Dto;

namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Keeps the notepad tabs on the disk: their settings in one file, and the text of each tab in a file named after it.
/// </summary>
public interface INotepadStore
{
	#region Methods
	/// <summary>
	/// Erases the file of the text of a tab from the disk; a symbolic link stays as it is.
	/// </summary>
	void Erase(string fileName);

	/// <summary>
	/// Returns the names of the files of the texts of the tabs, hidden ones too, in no particular order; files of other
	/// kinds are left alone.
	/// </summary>
	string[] FindFileNames();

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
	/// Returns the settings of the tabs; <c>null</c> when there are none on the disk or they cannot be read.
	/// </summary>
	NotepadViewSettings? ReadSettings();

	/// <summary>
	/// Gives the file of the text of a tab another name; <c>false</c> when the file cannot be renamed.
	/// </summary>
	bool Rename(string fileName, string newFileName);

	/// <summary>
	/// Puts the bytes of the text of a tab in place of its file, a read-only or hidden one too, which then is neither;
	/// <c>false</c> when they cannot be written.
	/// </summary>
	bool Write(string fileName, byte[] contents);

	/// <summary>
	/// Puts the settings of the tabs in place of the ones on the disk.
	/// </summary>
	void WriteSettings(NotepadViewSettings settings);
	#endregion
}
