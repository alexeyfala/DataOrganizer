using Baksteen.Extensions.DeepCopy;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.Settings.Helpers;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.Settings.Services;

/// <summary>
/// The one place of the settings session: the edited copy, the theme preview, the decision to confirm a close, and the
/// save or the rollback at its end.
/// </summary>
public sealed class SettingsSession : ISettingsCloseGuard, ISettingsCommit, ISettingsDraft
{
	#region Properties
	/// <inheritdoc />
	public bool IsDirty => !Equals(_draft, _settingsStore.Settings);

	/// <summary>
	/// <c>True</c> when the edits are discarded.
	/// </summary>
	public bool IsDiscarded { get; private set; }

	/// <summary>
	/// <c>True</c> when the edits are to be saved.
	/// </summary>
	public bool IsSaved { get; private set; }

	/// <inheritdoc />
	public bool ShouldConfirmClose => !IsSaved && !IsDiscarded && IsDirty;
	#endregion

	#region Data
	/// <inheritdoc cref="ISettingsApplier" />
	private readonly ISettingsApplier _settingsApplier;

	/// <inheritdoc cref="IAppSettingsStore" />
	private readonly IAppSettingsStore _settingsStore;

	/// <inheritdoc cref="IAppThemeService" />
	private readonly IAppThemeService _themeService;

	/// <summary>
	/// Copy of the saved settings that the session edits.
	/// </summary>
	private AppSettings? _draft;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="SettingsSession" /> class.
	/// </summary>
	public SettingsSession(
		IAppSettingsStore settingsStore,
		IAppThemeService themeService,
		ISettingsApplier settingsApplier)
	{
		_settingsApplier = settingsApplier;

		_settingsStore = settingsStore;

		_themeService = themeService;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public AppSettings Begin()
	{
		_draft = _settingsStore.Settings.DeepCopy() ?? AppSettingsDefaults.Create();

		IsDiscarded = false;

		IsSaved = false;

		return _draft;
	}

	/// <inheritdoc />
	public void Discard() => IsDiscarded = true;

	/// <inheritdoc />
	public async Task<AppSettings?> EndAsync(CancellationToken token = default)
	{
		if (!IsSaved || _draft is not { } settings)
		{
			_themeService.ApplyFromSettings();

			return null;
		}

		// Captured before the overwrite, so that only a change applies.
		bool wasPersistingClipboard = _settingsStore
			.Settings
			.PersistClipboardHistory;

		int previousAutoLockMinutes = _settingsStore
			.Settings
			.AutoLockMinutes;

		_settingsStore.Overwrite(settings);

		_settingsStore.Save();

		await _settingsApplier
			.ApplySettingsAsync(
				settings,
				wasPersistingClipboard,
				previousAutoLockMinutes,
				token)
			.ConfigureAwait(false);

		return settings;
	}

	/// <inheritdoc />
	public void PreviewTheme(ThemeMode theme, ThemePrimaryColor primaryColor, ThemeSecondaryColor secondaryColor)
	{
		_themeService.SetTheme(
			theme,
			primaryColor,
			secondaryColor);
	}

	/// <inheritdoc />
	public void Save() => IsSaved = true;
	#endregion
}
