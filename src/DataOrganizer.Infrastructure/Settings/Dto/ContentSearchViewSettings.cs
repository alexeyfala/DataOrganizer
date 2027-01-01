namespace DataOrganizer.Infrastructure.Settings.Dto;

/// <summary>
/// The state of the content search panel, kept between starts.
/// </summary>
public sealed class ContentSearchViewSettings
{
	#region Properties
	/// <summary>
	/// Height of the panel in pixels.
	/// </summary>
	public double Height { get; init; }

	/// <summary>
	/// <c>True</c> to tell upper case from lower case.
	/// </summary>
	public bool MatchCase { get; init; }

	/// <summary>
	/// <c>True</c> to search the groups and the records of datasets.
	/// </summary>
	public bool SearchDatasets { get; init; } = true;

	/// <summary>
	/// <c>True</c> to search the texts of files.
	/// </summary>
	public bool SearchFiles { get; init; } = true;

	/// <summary>
	/// <c>True</c> to search the notes of folders, files and datasets.
	/// </summary>
	public bool SearchNotes { get; init; } = true;

	/// <summary>
	/// <c>True</c> to find whole words only.
	/// </summary>
	public bool WholeWord { get; init; }
	#endregion
}
