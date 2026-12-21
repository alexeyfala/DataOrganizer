using System.Collections.Generic;

namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Root container for the persisted clipboard log (the plaintext payload that is encrypted on disk).
/// </summary>
internal sealed class PersistedClipboardLog
{
	#region Properties
	/// <summary>
	/// Log entries, newest first.
	/// </summary>
	public IReadOnlyList<PersistedClipboardEntryBase> Entries { get; init; } = [];

	/// <summary>
	/// Payload schema version (see <see cref="CurrentVersion" />).
	/// </summary>
	public int Version { get; init; } = CurrentVersion;
	#endregion

	#region Data
	/// <summary>
	/// Current payload schema version. Bump when the persisted layout changes.
	/// </summary>
	public const int CurrentVersion = 1;
	#endregion
}
