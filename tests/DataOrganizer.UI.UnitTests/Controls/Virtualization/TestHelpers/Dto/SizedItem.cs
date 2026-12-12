namespace DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;

/// <summary>
/// Item of a list with the height of its view; each instance is an item of its own.
/// </summary>
internal sealed class SizedItem
{
	#region Properties
	/// <summary>
	/// Height of the view of the item.
	/// </summary>
	public required double Height { get; init; }
	#endregion
}
