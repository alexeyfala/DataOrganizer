namespace DataOrganizer.Infrastructure.Settings.Dto;

/// <summary>
/// The stored position of a window.
/// </summary>
public class PositionSettings
{
	#region Properties
	/// <summary>
	/// The X coordinate of the window; <c>null</c> when none is stored, so the window goes to its default place.
	/// </summary>
	public int? X { get; init; }

	/// <summary>
	/// The Y coordinate of the window; <c>null</c> when none is stored, so the window goes to its default place.
	/// </summary>
	public int? Y { get; init; }
	#endregion
}
