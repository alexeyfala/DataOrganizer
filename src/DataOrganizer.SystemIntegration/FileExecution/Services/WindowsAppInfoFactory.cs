using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Helpers;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.Versioning;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <summary>
/// Windows implementation of <see cref="IAppInfoFactory" />, which takes the icon of the program from the shell.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsAppInfoFactory : IAppInfoFactory
{
	#region Methods
	/// <inheritdoc />
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows shell, runs only on Windows")]
	public AssociatedAppInfo? CreateFromPath(string appPath)
	{
		if (string.IsNullOrEmpty(appPath))
		{
			return null;
		}

		return new()
		{
			AppName = Path.GetFileNameWithoutExtension(appPath),
			AppPath = appPath,
			IconPng = ShellIconLoader.TryLoad(appPath)
		};
	}
	#endregion
}
