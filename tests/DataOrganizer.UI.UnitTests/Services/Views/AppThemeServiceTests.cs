using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Headless.NUnit;
using Avalonia.Styling;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.Settings.Helpers;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.UI.Services.Views;
using Material.Colors;
using Material.Styles.Themes;
using Material.Styles.Themes.Base;
using NSubstitute;

namespace DataOrganizer.UI.UnitTests.Services.Views;

/// <summary>
/// Tests of <see cref="AppThemeService" /> type.
/// </summary>
[TestFixture]
internal sealed class AppThemeServiceTests
{
	#region Data
	/// <summary>
	/// Theme of the application as it was before a test changed it.
	/// </summary>
	private SavedTheme? _saved;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="AppThemeService.ApplyFromSettings" />: the theme held by the settings reaches the application.
	/// </summary>
	[AvaloniaTest]
	public void ApplyFromSettings_Applies_The_Theme_Of_The_Settings()
	{
		// Arrange
		AppSettings settings = AppSettingsDefaults.Create();

		settings.Theme = ThemeMode.Light;

		settings.PrimaryColor = ThemePrimaryColor.Purple;

		settings.SecondaryColor = ThemeSecondaryColor.Lime;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsStore settingsStore = Substitute.For<IAppSettingsStore>();

			settingsStore
				.Settings
				.Returns(settings);

			builder.RegisterInstance(settingsStore);
		});

		AppThemeService sut = mock.Create<AppThemeService>(TypedParameter.From(Application.Current!));

		// Act
		sut.ApplyFromSettings();

		// Assert
		MaterialTheme theme = Application
			.Current!
			.LocateMaterialTheme<MaterialTheme>();

		theme
			.BaseTheme
			.Should()
			.Be(BaseThemeMode.Light);

		theme
			.PrimaryColor
			.Should()
			.Be(PrimaryColor.Purple);

		theme
			.SecondaryColor
			.Should()
			.Be(SecondaryColor.Lime);
	}

	/// <summary>
	/// Remembers the theme of the application, which the tests change in place.
	/// </summary>
	[SetUp]
	public void RememberTheme()
	{
		Application application = Application.Current!;

		MaterialTheme theme = application.LocateMaterialTheme<MaterialTheme>();

		_saved = new()
		{
			BaseTheme = theme.BaseTheme,
			Primary = theme.PrimaryColor,
			Secondary = theme.SecondaryColor,
			Variant = application.RequestedThemeVariant!
		};
	}

	/// <summary>
	/// Puts the theme of the application back, so that a change does not reach the tests that follow.
	/// </summary>
	[TearDown]
	public void RestoreTheme()
	{
		if (_saved is not { } saved)
		{
			return;
		}

		Application application = Application.Current!;

		MaterialTheme theme = application.LocateMaterialTheme<MaterialTheme>();

		theme.BaseTheme = saved.BaseTheme;

		theme.PrimaryColor = saved.Primary;

		theme.SecondaryColor = saved.Secondary;

		application.RequestedThemeVariant = saved.Variant;

		_saved = null;
	}

	/// <summary>
	/// <see cref="AppThemeService.SetTheme" />: the mode reaches both the Material theme and the
	/// requested variant of the application, and the colours reach the theme.
	/// </summary>
	[AvaloniaTest]
	public void SetTheme_Applies_The_Mode_And_The_Colors()
	{
		// Arrange
		Application application = Application.Current!;

		using AutoMock mock = AutoMock.GetLoose();

		AppThemeService sut = mock.Create<AppThemeService>(TypedParameter.From(application));

		// Act
		sut.SetTheme(
			ThemeMode.Dark,
			ThemePrimaryColor.Indigo,
			ThemeSecondaryColor.Cyan);

		// Assert
		MaterialTheme theme = application.LocateMaterialTheme<MaterialTheme>();

		theme
			.BaseTheme
			.Should()
			.Be(BaseThemeMode.Dark);

		theme
			.PrimaryColor
			.Should()
			.Be(PrimaryColor.Indigo);

		theme
			.SecondaryColor
			.Should()
			.Be(SecondaryColor.Cyan);

		application
			.RequestedThemeVariant
			.Should()
			.Be(ThemeVariant.Dark);
	}

	/// <summary>
	/// <see cref="AppThemeService.SetTheme" />: each mode reaches the Material theme and gives the application its variant.
	/// </summary>
	[AvaloniaTest]
	[TestCase(ThemeMode.Dark, ThemeMode.Inherit, BaseThemeMode.Inherit, "Default")]
	[TestCase(ThemeMode.Inherit, ThemeMode.Light, BaseThemeMode.Light, "Light")]
	[TestCase(ThemeMode.Light, ThemeMode.Dark, BaseThemeMode.Dark, "Dark")]
	public void SetTheme_Gives_The_Application_The_Variant_Of_The_Mode(
		ThemeMode previous,
		ThemeMode mode,
		BaseThemeMode expectedBaseTheme,
		string expectedVariant)
	{
		// Arrange
		Application application = Application.Current!;

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(application));

		AppThemeService sut = mock.Create<AppThemeService>();

		// Another mode set first makes the mode under test a change of the theme.
		sut.SetTheme(
			previous,
			ThemePrimaryColor.Teal,
			ThemeSecondaryColor.Amber);

		// Act
		sut.SetTheme(
			mode,
			ThemePrimaryColor.Teal,
			ThemeSecondaryColor.Amber);

		// Assert
		MaterialTheme theme = application.LocateMaterialTheme<MaterialTheme>();

		theme.BaseTheme
			.Should()
			.Be(expectedBaseTheme);

		application.RequestedThemeVariant!.Key
			.Should()
			.Be(expectedVariant);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Theme of the application that a test puts back.
	/// </summary>
	private sealed record SavedTheme
	{
		#region Properties
		/// <summary>
		/// Base theme of the Material theme.
		/// </summary>
		public required BaseThemeMode BaseTheme { get; init; }

		/// <summary>
		/// Primary color of the Material theme.
		/// </summary>
		public required PrimaryColor Primary { get; init; }

		/// <summary>
		/// Secondary color of the Material theme.
		/// </summary>
		public required SecondaryColor Secondary { get; init; }

		/// <summary>
		/// Theme variant the application requests.
		/// </summary>
		public required ThemeVariant Variant { get; init; }
		#endregion
	}
	#endregion
}
