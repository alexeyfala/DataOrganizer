namespace DataOrganizer.UI.Dto;

/// <summary>
/// Item that a virtualizing panel lays out the other shown items from.
/// </summary>
internal readonly record struct LayoutAnchor
{
	#region Properties
	/// <summary>
	/// Index of the item.
	/// </summary>
	public required int Index { get; init; }

	/// <summary>
	/// <c>True</c> at the end of the list, where the last item is placed at the bottom of the viewport.
	/// </summary>
	public bool IsEnd { get; init; }

	/// <summary>
	/// <c>True</c> for the item shown at the top, which the scroll presenter keeps in place.
	/// </summary>
	public bool IsHeld { get; init; }

	/// <summary>
	/// <c>True</c> for an item that the panel puts where the scroll presenter is to keep it.
	/// </summary>
	public bool IsSeeded { get; init; }

	/// <summary>
	/// Where the item starts against the top of the viewport.
	/// </summary>
	public required double Y { get; init; }
	#endregion
}
