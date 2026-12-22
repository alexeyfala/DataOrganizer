using DataOrganizer.Infrastructure.Settings.Dto;

namespace DataOrganizer.Infrastructure.Settings.Interfaces;

/// <summary>
/// Changes the application settings and persists them in a file.
/// </summary>
internal interface IAppSettingsWriter : IAppSettingsStore
{
	#region Methods
	/// <summary>
	/// Overwrites <see cref="IAppSettingsStore.Settings" /> from <paramref name="value" />.
	/// </summary>
	void Overwrite(AppSettings value);

	/// <summary>
	/// Saves <see cref="IAppSettingsStore.Settings" /> in a file.
	/// </summary>
	void Save();
	#endregion
}
