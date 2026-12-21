using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;

namespace DataOrganizer.SystemIntegration.Clipboard.Services;

/// <inheritdoc cref="IClipboardLogSessionState" />
internal sealed class ClipboardLogSessionState : IClipboardLogSessionState
{
	#region Properties
	/// <inheritdoc />
	public ClipboardLogEntryFilter ActiveFilter { get; set; }
	#endregion
}
