using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Shared.Common;
using Generator.Equals;
using System;

namespace DataOrganizer.Infrastructure.Settings.Dto;

/// <summary>
/// Application settings.
/// </summary>
/// <remarks>
/// A class, as the settings change in place; compared by value, so a draft tells whether it differs from the stored
/// settings.
/// </remarks>
[Equatable]
public sealed partial class AppSettings
{
	#region Properties
	/// <summary>
	/// Minutes of inactivity after which the decrypted contents are hidden; <c>0</c> disables the auto-lock.
	/// </summary>
	public int AutoLockMinutes { get; set; }

	/// <summary>
	/// <c>True</c> when a check for a newer application version runs on startup.
	/// </summary>
	public bool CheckForUpdates { get; set; } = !AppInfo.IsDebug;

	/// <summary>
	/// Application language.
	/// </summary>
	public required string Language { get; set; }

	/// <summary>
	/// Version already offered to the user, so it is not offered again.
	/// </summary>
	public string? LastNotifiedVersion { get; set; }

	/// <summary>
	/// Timestamp of the last completed update check, in UTC.
	/// </summary>
	public DateTimeOffset? LastUpdateCheckAt { get; set; }

	/// <summary>
	/// <c>True</c> when the clipboard history is kept, encrypted, between sessions.
	/// </summary>
	public bool PersistClipboardHistory { get; set; }

	/// <summary>
	/// Material design primary color.
	/// </summary>
	public required ThemePrimaryColor PrimaryColor { get; set; }

	/// <summary>
	/// Material design secondary color.
	/// </summary>
	public required ThemeSecondaryColor SecondaryColor { get; set; }

	/// <summary>
	/// <c>True</c> when the favorites popup opens on hovering over the fix toggle.
	/// </summary>
	public bool ShowFavoritesOnHover { get; set; }

	/// <summary>
	/// Application theme: inherited from the system, light or dark.
	/// </summary>
	public required ThemeMode Theme { get; set; }

	/// <summary>
	/// <c>True</c> when the clipboard history is tracked.
	/// </summary>
	public bool TrackClipboardHistory { get; set; }

	/// <summary>
	/// <c>True</c> when hotkeys are tracked.
	/// </summary>
	public bool TrackHotkeys { get; set; }
	#endregion
}
