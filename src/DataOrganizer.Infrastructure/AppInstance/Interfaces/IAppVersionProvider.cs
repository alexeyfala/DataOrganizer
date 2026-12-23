namespace DataOrganizer.Infrastructure.AppInstance.Interfaces;

/// <summary>
/// Provides the running application version.
/// </summary>
internal interface IAppVersionProvider
{
	#region Properties
	/// <summary>
	/// Version of the running application.
	/// </summary>
	string? CurrentVersion { get; }
	#endregion
}
