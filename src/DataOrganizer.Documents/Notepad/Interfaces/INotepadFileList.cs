namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Lists the files of the texts of the notepad tabs, each of which is named after its tab.
/// </summary>
public interface INotepadFileList
{
	#region Methods
	/// <summary>
	/// Returns the names of the files of the texts of the tabs, hidden ones too, in no particular order; files of other
	/// kinds are left alone.
	/// </summary>
	string[] FindFileNames();
	#endregion
}
