using AwesomeAssertions;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Services;
using System;
using System.Text.Json;

namespace DataOrganizer.Infrastructure.UnitTests.Settings.Dto;

/// <summary>
/// Guards that the application settings left by an earlier build still open.
/// </summary>
[TestFixture]
internal sealed class AppSettingsFormatCompatibilityTests
{
	#region Data
	/// <summary>
	/// Application settings as an earlier build wrote them.
	/// </summary>
	private const string RecordedAppSettings = """
		{
		  "AutoLockMinutes": 15,
		  "CheckForUpdates": false,
		  "Language": "ru-RU",
		  "LastNotifiedVersion": "0.2.0",
		  "LastUpdateCheckAt": "2026-10-12T20:48:52+00:00",
		  "PersistClipboardHistory": true,
		  "PrimaryColor": 33,
		  "SecondaryColor": 167,
		  "ShowFavoritesOnHover": true,
		  "Theme": 2,
		  "TrackClipboardHistory": true,
		  "TrackHotkeys": true
		}
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the application settings
	/// that an earlier build wrote are read whole.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_App_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		AppSettings? result = sut.Deserialize<AppSettings>(
			RecordedAppSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(new AppSettings
			{
				AutoLockMinutes = 15,
				CheckForUpdates = false,
				Language = "ru-RU",
				LastNotifiedVersion = "0.2.0",
				LastUpdateCheckAt = new DateTimeOffset(2026, 10, 12, 20, 48, 52, TimeSpan.Zero),
				PersistClipboardHistory = true,
				PrimaryColor = ThemePrimaryColor.Purple,
				SecondaryColor = ThemeSecondaryColor.Lime,
				ShowFavoritesOnHover = true,
				Theme = ThemeMode.Dark,
				TrackClipboardHistory = true,
				TrackHotkeys = true
			});
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: settings written before
	/// the check for updates have it turned on.
	/// </summary>
	[Test]
	public void Deserialize_Turns_The_Update_Check_On_For_Settings_Without_It()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		AppSettings? result = sut.Deserialize<AppSettings>(
			"""
			{
			  "Language": "ru-RU",
			  "PrimaryColor": 33,
			  "SecondaryColor": 167,
			  "Theme": 2
			}
			""",
			JsonDefaults.StrictReadOptions);

		// Assert
		result!.CheckForUpdates
			.Should()
			.BeTrue();
	}
	#endregion
}
