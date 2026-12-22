using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Infrastructure.Settings.Helpers;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Infrastructure.UnitTests.Settings.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.Dialogs;
using Material.Colors;
using NSubstitute;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.Dialogs;

/// <summary>
/// Tests of <see cref="SettingsViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class SettingsViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="SettingsViewModel.AutoLockMinutes" />: selecting a delay writes it into the draft.
	/// </summary>
	[Test]
	public void AutoLockMinutes_Writes_The_Draft()
	{
		// Arrange
		const int minutes = 5;

		AppSettings draft = SettingsFactory.CreateSettings();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.AutoLockMinutes = minutes;

		// Assert
		draft.AutoLockMinutes
			.Should()
			.Be(minutes);
	}

	/// <summary>
	/// <see cref="SettingsViewModel.CheckForUpdates" />: toggling the flag writes it into the draft.
	/// </summary>
	[Test]
	public void CheckForUpdates_Writes_The_Draft()
	{
		// Arrange
		AppSettings draft = SettingsFactory.CreateSettings(checkForUpdates: false);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.CheckForUpdates = true;

		// Assert
		draft.CheckForUpdates
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.DiscardAndClose" />: the changed settings neither ask for a confirmation on close nor
	/// get saved, and the dialog closes.
	/// </summary>
	[Test]
	public async Task DiscardAndClose_Drops_The_Changes_And_Closes_The_Dialog()
	{
		// Arrange
		IDialogHostCloser dialogHostCloser = Substitute.For<IDialogHostCloser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(dialogHostCloser);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		sut.CheckForUpdates = !sut.CheckForUpdates;

		// Act
		sut.DiscardAndClose();

		AppSettings? saved = await mock
			.Create<ISettingsCommit>()
			.EndAsync();

		// Assert
		mock.Create<ISettingsCloseGuard>().ShouldConfirmClose
			.Should()
			.BeFalse();

		saved
			.Should()
			.BeNull();

		dialogHostCloser
			.Received(1)
			.Close();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.Language" />: choosing a language writes its name into the draft.
	/// </summary>
	[Test]
	public void Language_Writes_The_Draft()
	{
		// Arrange
		const string language = "ja-JP";

		AppSettings draft = SettingsFactory.CreateSettings(language: "en-US");

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.Language = new(language);

		// Assert
		draft.Language
			.Should()
			.Be(language);
	}

	/// <summary>
	/// <see cref="SettingsViewModel.PrimaryColor" />: setting the primary color applies it and triggers a material theme update.
	/// </summary>
	[Test]
	public void PrimaryColor_Previews_The_Theme()
	{
		// Arrange
		const ThemePrimaryColor primaryColor = ThemePrimaryColor.Red;

		IAppThemeService themeService = Substitute.For<IAppThemeService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(themeService);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.PrimaryColor = primaryColor;

		// Assert
		sut.PrimaryColor
			.Should()
			.Be(primaryColor);

		themeService.Received().SetTheme(
			Arg.Any<ThemeMode>(),
			Arg.Any<ThemePrimaryColor>(),
			Arg.Any<ThemeSecondaryColor>());
	}

	/// <summary>
	/// <see cref="SettingsViewModel.PrimaryColors" />: the choice holds the primary colors of Material design, in its order.
	/// </summary>
	[Test]
	public void PrimaryColors_Lists_The_Primary_Colors_Of_Material_Design()
	{
		// Act
		string[] result = [.. SettingsViewModel.PrimaryColors.Select(x => x.ToString())];

		// Assert
		result
			.Should()
			.Equal(Enum.GetNames<PrimaryColor>());
	}

	/// <summary>
	/// <see cref="SettingsViewModel.RestoreDefaultSettingsCommand" /> CanExecute.
	/// </summary>
	[Test]
	public void RestoreDefaultSettingsCommand_CanExecute_Returns_False_When_The_View_Already_Holds_Defaults()
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings(trackHotkeys: true);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(settings);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Assert
		sut.RestoreDefaultSettingsCommand
			.CanExecute(null)
			.Should()
			.BeTrue();

		// Act
		sut
			.RestoreDefaultSettingsCommand
			.Execute(null);

		// Assert
		sut.RestoreDefaultSettingsCommand
			.CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.RestoreDefaultSettingsCommand" />: fills the view and the draft with the default values,
	/// keeps the update bookkeeping and leaves the result unsaved.
	/// </summary>
	[Test]
	public void RestoreDefaultSettingsCommand_Fills_Defaults_Without_Saving()
	{
		// Arrange
		AppSettings draft = SettingsFactory.CreateSettings(
			trackHotkeys: true,
			lastNotifiedVersion: "9.9.9",
			lastUpdateCheckAt: DateTimeOffset.UnixEpoch);

		ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		AppSettings expected = AppSettingsDefaults.Create();

		expected.LastNotifiedVersion = draft.LastNotifiedVersion;

		expected.LastUpdateCheckAt = draft.LastUpdateCheckAt;

		// Act
		sut
			.RestoreDefaultSettingsCommand
			.Execute(null);

		// Assert
		sut.TrackHotkeys
			.Should()
			.Be(expected.TrackHotkeys);

		draft
			.Should()
			.Be(expected);

		settingsDraft
			.DidNotReceive()
			.Save();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.SaveAndClose" />: the session ends with the edited settings saved, and the dialog
	/// closes.
	/// </summary>
	[Test]
	public async Task SaveAndClose_Saves_The_Settings_And_Closes_The_Dialog()
	{
		// Arrange
		IDialogHostCloser dialogHostCloser = Substitute.For<IDialogHostCloser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(dialogHostCloser);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		sut.CheckForUpdates = !sut.CheckForUpdates;

		// Act
		sut.SaveAndClose();

		AppSettings? saved = await mock
			.Create<ISettingsCommit>()
			.EndAsync();

		// Assert
		saved!.CheckForUpdates
			.Should()
			.Be(sut.CheckForUpdates);

		dialogHostCloser
			.Received(1)
			.Close();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.SaveAndCloseCommand" /> CanExecute.
	/// </summary>
	[Test]
	public void SaveAndCloseCommand_CanExecute_Returns_False_When_Settings_Not_Changed()
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(settings);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		bool canExecute = sut
			.SaveAndCloseCommand
			.CanExecute(null);

		// Assert
		canExecute
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.SaveAndCloseCommand" /> CanExecute.
	/// </summary>
	[Test]
	public void SaveAndCloseCommand_CanExecute_Returns_True_After_Settings_Are_Changed()
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings();

		settings.TrackHotkeys = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(settings);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.TrackHotkeys = true;

		bool canExecute = sut
			.SaveAndCloseCommand
			.CanExecute(null);

		// Assert
		canExecute
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.SecondaryColor" />: setting the secondary color applies it and triggers a material theme update.
	/// </summary>
	[Test]
	public void SecondaryColor_Previews_The_Theme()
	{
		// Arrange
		const ThemeSecondaryColor secondaryColor = ThemeSecondaryColor.Red;

		IAppThemeService themeService = Substitute.For<IAppThemeService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(themeService);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.SecondaryColor = secondaryColor;

		// Assert
		sut.SecondaryColor
			.Should()
			.Be(secondaryColor);

		themeService.Received().SetTheme(
			Arg.Any<ThemeMode>(),
			Arg.Any<ThemePrimaryColor>(),
			Arg.Any<ThemeSecondaryColor>());
	}

	/// <summary>
	/// <see cref="SettingsViewModel.SecondaryColors" />: the choice holds the accent colors of Material design, in its order.
	/// </summary>
	[Test]
	public void SecondaryColors_Lists_The_Secondary_Colors_Of_Material_Design()
	{
		// Act
		string[] result = [.. SettingsViewModel.SecondaryColors.Select(x => x.ToString())];

		// Assert
		result
			.Should()
			.Equal(Enum.GetNames<SecondaryColor>());
	}

	/// <summary>
	/// <see cref="SettingsViewModel.SelectedCategoryIndex" />: starts from the category kept for the session
	/// and writes the newly selected one back to it.
	/// </summary>
	[Test]
	public void SelectedCategoryIndex_Is_Restored_From_And_Written_To_The_Session_State()
	{
		// Arrange
		SettingsSessionState sessionState = new() { LastCategoryIndex = 2 };

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance<ISettingsSessionState>(sessionState);

			builder
				.RegisterType<SettingsSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Assert
		sut.SelectedCategoryIndex
			.Should()
			.Be(2);

		// Act
		sut.SelectedCategoryIndex = 3;

		// Assert
		sessionState.LastCategoryIndex
			.Should()
			.Be(3);
	}

	/// <summary>
	/// <see cref="SettingsViewModel.ShowFavoritesOnHover" />: enabling the flag writes it into the draft.
	/// </summary>
	[Test]
	public void ShowFavoritesOnHover_Writes_The_Draft()
	{
		// Arrange
		AppSettings draft = SettingsFactory.CreateSettings();

		draft.ShowFavoritesOnHover = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.ShowFavoritesOnHover = true;

		// Assert
		draft.ShowFavoritesOnHover
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.Theme" />: choosing a theme writes it into the draft and shows it at once.
	/// </summary>
	[Test]
	public void Theme_Writes_The_Draft_And_Previews_It([Values] ThemeMode theme)
	{
		// Arrange
		AppSettings draft = SettingsFactory.CreateSettings();

		// Another theme first, so that the chosen one is a change.
		draft.Theme = theme == ThemeMode.Dark
			? ThemeMode.Light
			: ThemeMode.Dark;

		ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.Theme = theme;

		// Assert
		draft.Theme
			.Should()
			.Be(theme);

		settingsDraft.Received(1).PreviewTheme(
			theme,
			Arg.Any<ThemePrimaryColor>(),
			Arg.Any<ThemeSecondaryColor>());
	}

	/// <summary>
	/// <see cref="SettingsViewModel.TrackClipboardHistory" />: enabling the flag writes it into the draft.
	/// </summary>
	[Test]
	public void TrackClipboardHistory_Writes_The_Draft()
	{
		// Arrange
		AppSettings draft = SettingsFactory.CreateSettings();

		draft.TrackClipboardHistory = false;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.TrackClipboardHistory = true;

		// Assert
		draft.TrackClipboardHistory
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="SettingsViewModel.TrackHotkeys" />: enabling the flag writes it into the draft.
	/// </summary>
	[Test]
	public void TrackHotkeys_Writes_The_Draft()
	{
		// Arrange
		AppSettings draft = SettingsFactory.CreateSettings(trackHotkeys: false);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISettingsDraft settingsDraft = Substitute.For<ISettingsDraft>();

			settingsDraft
				.Begin()
				.Returns(draft);

			builder.RegisterInstance(settingsDraft);
		});

		SettingsViewModel sut = mock.Create<SettingsViewModel>();

		// Act
		sut.TrackHotkeys = true;

		// Assert
		draft.TrackHotkeys
			.Should()
			.BeTrue();
	}
	#endregion
}
