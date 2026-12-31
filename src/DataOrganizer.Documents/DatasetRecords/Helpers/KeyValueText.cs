namespace DataOrganizer.Documents.DatasetRecords.Helpers;

/// <summary>
/// Composes the text of a key with its value for a copy.
/// </summary>
public static class KeyValueText
{
	#region Methods
	/// <summary>
	/// Returns <paramref name="key" /> and <paramref name="value" /> with four spaces between them.
	/// </summary>
	public static string Compose(string? key, string? value) => $"{key}    {value}";
	#endregion
}
