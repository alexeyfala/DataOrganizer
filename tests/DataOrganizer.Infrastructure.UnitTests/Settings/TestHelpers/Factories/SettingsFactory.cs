using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using System;

namespace DataOrganizer.Infrastructure.UnitTests.Settings.TestHelpers.Factories;

/// <summary>
/// Factory methods that build application settings.
/// </summary>
internal static class SettingsFactory
{
	#region Methods
	/// <summary>
	/// Creates an <see cref="AppSettings" /> object with fixed values.
	/// </summary>
	public static AppSettings CreateSettings(
		in bool trackHotkeys = false,
		in int autoLockMinutes = 0,
		string language = "ja-JP",
		bool checkForUpdates = true,
		string? lastNotifiedVersion = null,
		DateTimeOffset? lastUpdateCheckAt = null,
		bool persistClipboardHistory = false)
	{
		return new()
		{
			AutoLockMinutes = autoLockMinutes,
			CheckForUpdates = checkForUpdates,
			Language = language,
			LastNotifiedVersion = lastNotifiedVersion,
			LastUpdateCheckAt = lastUpdateCheckAt,
			PersistClipboardHistory = persistClipboardHistory,
			PrimaryColor = ThemePrimaryColor.Red,
			SecondaryColor = ThemeSecondaryColor.Red,
			Theme = ThemeMode.Dark,
			TrackHotkeys = trackHotkeys
		};
	}
	#endregion
}
