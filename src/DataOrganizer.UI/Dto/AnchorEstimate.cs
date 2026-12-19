namespace DataOrganizer.UI.Dto;

/// <summary>
/// Item at the top of a viewport that a virtualizing panel finds by the heights of the items and their estimate.
/// </summary>
internal readonly record struct AnchorEstimate
{
	#region Properties
	/// <summary>
	/// Index of the item.
	/// </summary>
	public required int Index { get; init; }

	/// <summary>
	/// <c>True</c> at the end of the list, where the last item is placed at the bottom of the viewport.
	/// </summary>
	public required bool IsEnd { get; init; }

	/// <summary>
	/// Where the item starts against the top of the viewport.
	/// </summary>
	public required double Y { get; init; }
	#endregion
}
