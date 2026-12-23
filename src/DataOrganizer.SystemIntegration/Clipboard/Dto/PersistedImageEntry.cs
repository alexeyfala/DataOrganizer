namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Persisted image entry backed by the original full-size PNG bytes.
/// </summary>
internal sealed class PersistedImageEntry : PersistedClipboardEntryBase
{
	#region Properties
	/// <summary>
	/// Original full-size PNG bytes.
	/// </summary>
	public byte[] OriginalPng { get; init; } = [];
	#endregion
}
