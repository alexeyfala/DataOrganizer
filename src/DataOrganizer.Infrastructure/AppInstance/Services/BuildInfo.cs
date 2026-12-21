using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Common;
using System.Diagnostics.CodeAnalysis;

namespace DataOrganizer.Infrastructure.AppInstance.Services;

/// <summary>
/// Reports the build configuration of the running application.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Depends on the build configuration")]
internal sealed class BuildInfo : IBuildInfo
{
	#region Properties
	/// <inheritdoc />
	public bool IsDebug => AppInfo.IsDebug;
	#endregion
}
