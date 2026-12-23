using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Helpers;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Extensions;
using System;
using System.Linq;

namespace DataOrganizer.Infrastructure.Settings.Services;

/// <inheritdoc cref="IAppSettingsWriter" />
internal sealed class AppSettingsStore : IAppSettingsWriter
{
	#region Properties
	/// <inheritdoc />
	public AppSettings Settings { get; }
	#endregion

	#region Data
	/// <inheritdoc cref="IAppEnvironment" />
	private readonly IAppEnvironment _appEnvironment;

	/// <inheritdoc cref="IJsonFileStore" />
	private readonly IJsonFileStore _jsonFileStore;
	#endregion

	#region Constructors
	/// <summary>
	/// Loads the settings from their file.
	/// </summary>
	public AppSettingsStore(IAppEnvironment appEnvironment, IJsonFileStore jsonFileStore)
	{
		_appEnvironment = appEnvironment;

		_jsonFileStore = jsonFileStore;

		Settings = LoadFromFile();
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Overwrite(AppSettings value) => value.CopyPropertiesTo(Settings);

	/// <inheritdoc />
	public void Save() => _jsonFileStore.Write(Settings, GetFilePath());
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the path of the settings file.
	/// </summary>
	private string GetFilePath() => _appEnvironment.GetSettingsFilePath(nameof(AppSettings));

	/// <summary>
	/// Loads <see cref="AppSettings" /> data from a file.
	/// Falls back to the default settings when the file is missing or malformed, and to English for a language the
	/// application does not have.
	/// </summary>
	private AppSettings LoadFromFile()
	{
		if (_jsonFileStore.Read<AppSettings>(GetFilePath()) is not { } settings || !settings.IsNotDefault())
		{
			return AppSettingsDefaults.Create();
		}

		bool isKnownLanguage = AppSettingsDefaults
			.Languages
			.Any(x => string.Equals(x.Name, settings.Language, StringComparison.OrdinalIgnoreCase));

		if (!isKnownLanguage)
		{
			settings.Language = AppSettingsDefaults.Languages[0].Name;
		}

		return settings;
	}
	#endregion
}
