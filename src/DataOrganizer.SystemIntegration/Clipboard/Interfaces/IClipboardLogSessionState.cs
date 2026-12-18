using DataOrganizer.SystemIntegration.Clipboard.Enums;

namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Holds the state of the clipboard log window that lives only for the current application session and is never
/// written to the settings files.
/// </summary>
public interface IClipboardLogSessionState
{
	#region Properties
	/// <summary>
	/// The type filter chosen last.
	/// </summary>
	ClipboardLogEntryFilter ActiveFilter { get; set; }
	#endregion
}
