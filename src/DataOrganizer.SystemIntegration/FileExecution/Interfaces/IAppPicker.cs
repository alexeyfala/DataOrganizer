using DataOrganizer.SystemIntegration.FileExecution.Dto;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Interfaces;

/// <summary>
/// Bridge between OS-level "open with" candidate enumeration and the UI dialog
/// that lets the user pick one of the candidates.
/// </summary>
internal interface IAppPicker
{
	#region Methods
	/// <summary>
	/// Enumerates applications that can open <paramref name="filePath" /> and shows the
	/// picker dialog. Returns the selected <see cref="AssociatedAppInfo" /> or
	/// <c>null</c> when the user cancels or no candidates exist on the current OS.
	/// </summary>
	Task<AssociatedAppInfo?> PickAppAsync(string filePath, bool isSensitive);
	#endregion
}
