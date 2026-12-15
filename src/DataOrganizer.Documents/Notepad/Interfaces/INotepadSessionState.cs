namespace DataOrganizer.Documents.Notepad.Interfaces;

/// <summary>
/// Holds the state of the notepad that lives only for the current application session and is never written to the
/// settings files.
/// </summary>
public interface INotepadSessionState
{
	#region Properties
	/// <summary>
	/// Name of the file of the tab Ctrl+Tab goes back to.
	/// </summary>
	string? PreviousTabFileName { get; set; }
	#endregion
}
