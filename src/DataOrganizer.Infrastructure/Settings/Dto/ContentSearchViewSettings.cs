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
	/// <c>True</c> to find whole words only.
	/// </summary>
	public bool WholeWord { get; init; }
	#endregion
}
