using DataOrganizer.Documents.Notepad.Interfaces;

namespace DataOrganizer.Documents.Notepad.Services;

/// <inheritdoc cref="INotepadSessionState" />
internal sealed class NotepadSessionState : INotepadSessionState
{
	#region Properties
	/// <inheritdoc />
	public string? PreviousTabFileName { get; set; }
	#endregion
}
