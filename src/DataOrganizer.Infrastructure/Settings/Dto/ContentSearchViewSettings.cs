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
	#endregion
}
