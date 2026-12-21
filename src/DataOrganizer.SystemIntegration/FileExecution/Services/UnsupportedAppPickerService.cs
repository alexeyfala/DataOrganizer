using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <summary>
/// Stand-in for operating systems that have no application picker; reports no candidates.
/// </summary>
internal sealed class UnsupportedAppPickerService : IAppPickerService
{
	#region Methods
	/// <inheritdoc />
	public AssociatedAppInfo? CreateFromPath(string appPath) => null;

	/// <inheritdoc />
	public Task<AssociatedAppInfo?> PickAppAsync(string filePath)
	{
		return Task.FromResult<AssociatedAppInfo?>(null);
	}
	#endregion
}
