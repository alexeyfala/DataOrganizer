using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;

namespace DataOrganizer.SystemIntegration.Clipboard.Services;

/// <inheritdoc cref="IClipboardLogSessionState" />
public sealed class ClipboardLogSessionState : IClipboardLogSessionState
{
	#region Properties
	/// <inheritdoc />
	public ClipboardLogEntryFilter ActiveFilter { get; set; }
	#endregion
}
