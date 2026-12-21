using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.AppUpdates.Interfaces;

/// <summary>
/// Presents the update-available confirmation to the user.
/// </summary>
internal interface IUpdatePrompt
{
	#region Methods
	/// <summary>
	/// Asks whether to open the page of a newer application version.
	/// </summary>
	Task<bool> ConfirmUpdateAsync(string text);
	#endregion
}
