using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <summary>
/// Stand-in for operating systems that have no application picker; describes no program.
/// </summary>
internal sealed class UnsupportedAppInfoFactory : IAppInfoFactory
{
	#region Methods
	/// <inheritdoc />
	public AssociatedAppInfo? CreateFromPath(string appPath) => null;
	#endregion
}
