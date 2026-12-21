using DialogHostAvalonia;

namespace DataOrganizer.UI.Interfaces;

/// <summary>
/// Finds the dialog hosts of the open windows.
/// </summary>
internal interface IDialogHostFinder
{
	#region Methods
	/// <summary>
	/// Finds the dialog host with <paramref name="identifier" /> among the open windows.
	/// </summary>
	DialogHost? FindDialogHost(string identifier);
	#endregion
}
