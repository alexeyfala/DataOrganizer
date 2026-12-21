namespace DataOrganizer.Infrastructure.AppInstance.Interfaces;

/// <summary>
/// Provides facts about the build the application runs from.
/// </summary>
internal interface IBuildInfo
{
	#region Properties
	/// <summary>
	/// <c>True</c> in a Debug build.
	/// </summary>
	bool IsDebug { get; }
	#endregion
}
