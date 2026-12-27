using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.ContentSearch;
using NSubstitute;
using System;
using System.IO;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="ContentSearchViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchViewModelTests
{
	#region Data
	/// <summary>
	/// Height of the panel that was never opened.
	/// </summary>
	private const double DefaultHeight = 240.0;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ContentSearchViewModel(Serilog.ILogger, IMessenger, IWindowSettingsStore)" />: without stored settings the
	/// panel has its default height.
	/// </summary>
	[Test]
	public void Constructor_Takes_The_Default_Height_Without_Settings()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.Read<ContentSearchViewSettings>()
				.Returns((ContentSearchViewSettings?)null);

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Assert
		sut.Height
			.Should()
			.Be(DefaultHeight);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel(Serilog.ILogger, IMessenger, IWindowSettingsStore)" />: a stored height comes back,
	/// one that cannot size a view gives way to the default one.
	/// </summary>
	[TestCase(312.5, 312.5)]
	[TestCase(0.0, DefaultHeight)]
	[TestCase(-1.0, DefaultHeight)]
	[TestCase(double.PositiveInfinity, DefaultHeight)]
	public void Constructor_Takes_The_Stored_Height_That_Can_Size_A_View(double stored, double expected)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.Read<ContentSearchViewSettings>()
				.Returns(new ContentSearchViewSettings { Height = stored });

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Assert
		sut.Height
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the end of the window keeps the height of the panel.
	/// </summary>
	[Test]
	public void Dispose_Saves_The_Height()
	{
		// Arrange
		IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(windowSettings));

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Height = 312.5;

		// Act
		sut.Dispose();

		// Assert
		windowSettings
			.Received(1)
			.Write(Arg.Is<ContentSearchViewSettings>(x => x.Height == 312.5));
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: settings that cannot be written do not stop the window from closing.
	/// </summary>
	[Test]
	public void Dispose_Survives_Settings_That_Cannot_Be_Written()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.When(x => x.Write(Arg.Any<ContentSearchViewSettings>()))
				.Throw(new IOException());

			builder.RegisterInstance(windowSettings);
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Act
		Action act = sut.Dispose;

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ShowCommand" />: the search box is asked to take the focus also when the panel is
	/// open already.
	/// </summary>
	[Test]
	public void ShowCommand_Asks_For_The_Focus_Each_Time()
	{
		// Arrange
		int focusRequests = 0;

		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<StrongReferenceMessenger>()
			.As<IMessenger>());

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		using IDisposable subscription = sut
			.FocusSignal
			.Subscribe(_ => focusRequests++);

		// Act
		sut
			.ShowCommand
			.Execute(null);

		sut
			.ShowCommand
			.Execute(null);

		// Assert
		sut.IsOpen
			.Should()
			.BeTrue();

		focusRequests
			.Should()
			.Be(2);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ShowCommand" />: without a selection in the editor the search box keeps its text.
	/// </summary>
	[Test]
	public void ShowCommand_Keeps_The_Text_Without_A_Selection()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<StrongReferenceMessenger>()
			.As<IMessenger>());

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "typed";

		// Act
		sut
			.ShowCommand
			.Execute(null);

		// Assert
		sut.Text
			.Should()
			.Be("typed");
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ShowCommand" />: the text selected in the editor replaces the one of the search box.
	/// </summary>
	[Test]
	public void ShowCommand_Takes_The_Text_Selected_In_The_Editor()
	{
		// Arrange
		StrongReferenceMessenger messenger = new();

		messenger.Register<SelectedTextMessage>(this, static (_, message) =>
		{
			if (message.Source == SelectedTextSource.Editor)
			{
				message.Reply("selected");
			}
		});

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance<IMessenger>(messenger));

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "typed";

		// Act
		sut
			.ShowCommand
			.Execute(null);

		// Assert
		sut.Text
			.Should()
			.Be("selected");
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ShowWithText" />: the given text goes into the search box, and without one the box
	/// keeps its text; what is selected in the editor counts in neither case.
	/// </summary>
	[TestCase("given", "given")]
	[TestCase(null, "typed")]
	public void ShowWithText_Leaves_The_Selection_Of_The_Editor_Out(string? text, string expected)
	{
		// Arrange
		StrongReferenceMessenger messenger = new();

		messenger.Register<SelectedTextMessage>(this, static (_, message) => message.Reply("selected"));

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance<IMessenger>(messenger));

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "typed";

		// Act
		sut.ShowWithText(text);

		// Assert
		sut.Text
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ToggleCommand" />: the command hides the shown panel and shows the hidden one.
	/// </summary>
	[Test]
	public void ToggleCommand_Turns_The_Panel_Around([Values] bool wasOpen)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<StrongReferenceMessenger>()
			.As<IMessenger>());

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		if (wasOpen)
		{
			sut
				.ShowCommand
				.Execute(null);
		}

		// Act
		sut
			.ToggleCommand
			.Execute(null);

		// Assert
		sut.IsOpen
			.Should()
			.Be(!wasOpen);
	}
	#endregion
}
