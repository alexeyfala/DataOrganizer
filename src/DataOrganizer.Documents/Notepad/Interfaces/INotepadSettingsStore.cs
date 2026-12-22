using DataOrganizer.Documents.Notepad.Dto;

namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Keeps the settings of the notepad tabs on the disk, in one file.
/// </summary>
public interface INotepadSettingsStore
{
	#region Methods
	/// <summary>
	/// Returns the settings of the tabs; <c>null</c> when there are none on the disk or they cannot be read.
	/// </summary>
	NotepadViewSettings? Read();

	/// <summary>
	/// Puts the settings of the tabs in place of the ones on the disk.
	/// </summary>
	void Write(NotepadViewSettings settings);
	#endregion
}
