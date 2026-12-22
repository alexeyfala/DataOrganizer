using DataOrganizer.Security.Helpers;
using DataOrganizer.SystemIntegration.Clipboard.Enums;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Unlocks the on-disk history of the clipboard with a password.
/// </summary>
internal interface IClipboardLogUnlock
{
	#region Properties
	/// <summary>
	/// <c>True</c> when a password has already been set for the on-disk history, so the next
	/// unlock checks against it instead of creating a new one.
	/// </summary>
	bool HasPassword { get; }

	/// <summary>
	/// <c>True</c> when persistence is enabled in settings but the on-disk history has not
	/// been unlocked yet this session (the caller should prompt for a password).
	/// </summary>
	bool RequiresUnlock { get; }
	#endregion

	#region Methods
	/// <summary>
	/// Unlocks (or creates) the on-disk history with <paramref name="password" />, merges the
	/// loaded entries into the service and enables persistence for the session.
	/// </summary>
	Task<ClipboardLogStatus> TryUnlockAndMergeAsync(PinnedBuffer password);
	#endregion
}
