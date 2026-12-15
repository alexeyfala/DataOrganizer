namespace DataOrganizer.Documents.Notepad.Dto;

/// <summary>
/// Persisted tabs of <c>NotepadWindow</c>.
/// </summary>
public sealed class NotepadViewSettings
{
	#region Properties
	/// <summary>
	/// Name of the file of the selected tab.
	/// </summary>
	public required string? SelectedTabFileName { get; init; }

	/// <summary>
	/// Tabs in their order.
	/// </summary>
	public required NotepadTabSettings[] Tabs { get; init; }
	#endregion
}
