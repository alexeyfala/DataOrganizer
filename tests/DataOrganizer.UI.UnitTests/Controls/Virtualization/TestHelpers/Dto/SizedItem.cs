using CommunityToolkit.Mvvm.ComponentModel;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;

/// <summary>
/// Item of a list with the height of its view; each instance is an item of its own.
/// </summary>
internal sealed partial class SizedItem : ObservableObject
{
	#region Properties
	/// <summary>
	/// Height of the view of the item.
	/// </summary>
	[ObservableProperty]
	public partial double Height { get; set; }
	#endregion
}
