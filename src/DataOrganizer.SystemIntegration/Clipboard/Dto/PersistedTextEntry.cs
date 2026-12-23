using System.Diagnostics.CodeAnalysis;

namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Persisted plain-text entry, optionally carrying HTML / RTF companion formats.
/// The URL vs. plain-text distinction is re-derived on load, so it is not stored.
/// </summary>
internal sealed class PersistedTextEntry : PersistedClipboardEntryBase
{
	#region Properties
	/// <summary>
	/// Optional HTML companion format.
	/// </summary>
	public string? Html { get; init; }

	/// <summary>
	/// Optional RTF companion format.
	/// </summary>
	public string? Rtf { get; init; }

	/// <summary>
	/// Plain text content.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "A default for the serializer; every saved text entry has its text")]
	public string Text { get; init; } = string.Empty;
	#endregion
}
