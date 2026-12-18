using DataOrganizer.Infrastructure.Settings.Dto;

namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Persisted settings of <c>ClipboardLogWindow</c>.
/// </summary>
public sealed class ClipboardLogWindowSettings : PositionSizeSettings
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the window stays open on focus loss and after a restore.
	/// </summary>
	public bool KeepOpen { get; init; }
	#endregion
}
