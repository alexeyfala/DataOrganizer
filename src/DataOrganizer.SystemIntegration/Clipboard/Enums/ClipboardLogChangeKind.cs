namespace DataOrganizer.SystemIntegration.Clipboard.Enums;

/// <summary>
/// What happened to the in-memory clipboard log.
/// </summary>
public enum ClipboardLogChangeKind
{
	/// <summary>
	/// Content changed (an entry was captured, moved to the top, or trimmed).
	/// </summary>
	Updated,

	/// <summary>
	/// The user explicitly cleared the log.
	/// </summary>
	ClearedByUser,

	/// <summary>
	/// The log was cleared because tracking was turned off (not a user-initiated clear).
	/// </summary>
	ClearedOnStop
}
