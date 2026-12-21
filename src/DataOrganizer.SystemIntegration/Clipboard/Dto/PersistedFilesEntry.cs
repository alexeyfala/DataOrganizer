using System.Collections.Generic;

namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Persisted entry holding a captured list of filesystem items.
/// </summary>
internal sealed class PersistedFilesEntry : PersistedClipboardEntryBase
{
	#region Properties
	/// <summary>
	/// Captured file / folder items.
	/// </summary>
	public IReadOnlyList<PersistedFileSystemEntry> Files { get; init; } = [];
	#endregion
}
