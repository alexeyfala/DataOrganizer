using DataOrganizer.Infrastructure.Settings.Dto;

namespace DataOrganizer.Infrastructure.Settings.Interfaces;

/// <summary>
/// Holds the application settings.
/// </summary>
public interface IAppSettingsStore
{
	#region Properties
	/// <inheritdoc cref="AppSettings" />
	AppSettings Settings { get; }
	#endregion
}
