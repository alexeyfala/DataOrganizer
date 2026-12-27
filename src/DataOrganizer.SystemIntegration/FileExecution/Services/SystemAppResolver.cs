using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <summary>
/// Leaves the program that opens a file to the operating system.
/// </summary>
internal sealed class SystemAppResolver : IAppResolver
{
	#region Methods
	/// <inheritdoc />
	public Task<AppResolution> ResolveAsync(string filePath, bool isSensitive)
	{
		return Task.FromResult<AppResolution>(new SystemAppResolution());
	}
	#endregion
}
