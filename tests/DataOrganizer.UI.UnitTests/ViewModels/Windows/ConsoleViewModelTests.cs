using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Services;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.ViewModels.Windows;
using NSubstitute;
using System;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.ViewModels.Windows;

/// <summary>
/// Tests of <see cref="ConsoleViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class ConsoleViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="ConsoleViewModel.ClearCommand" />: removes the whole log.
	/// </summary>
	[AvaloniaTest]
	public void ClearCommand_Empties_The_Document()
	{
		// Arrange
		ConsoleLog consoleLog = new();

		AvaloniaLogText logText = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterInstance(logText)
				.As<ILogText>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		consoleLog.Write("record");

		// Act
		sut
			.ClearCommand
			.Execute(null);

		// Assert
		logText.Document.TextLength
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="ConsoleViewModel(IAppEnvironment, IConsoleLog, IDirectoryAccessor, IDispatcherAccessor, ILogText, IMessenger, IWindowSettingsStore)" />:
	/// a stored font size outside its limits takes the nearest one.
	/// </summary>
	[TestCase(0.0, FileEditorState.MinFontSize)]
	[TestCase(double.PositiveInfinity, FileEditorState.MaxFontSize)]
	public void Constructor_Keeps_The_Stored_Font_Size_Within_Its_Limits(double stored, double expected)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ConsoleWindowSettings settings = new()
			{
				FontSize = stored
			};

			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.Read<ConsoleWindowSettings>()
				.Returns(settings);

			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Assert
		sut.FontSize
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ConsoleViewModel(IAppEnvironment, IConsoleLog, IDirectoryAccessor, IDispatcherAccessor, ILogText, IMessenger, IWindowSettingsStore)" />:
	/// a console without stored settings starts from the defaults of its settings.
	/// </summary>
	[Test]
	public void Constructor_Starts_From_Defaults_Without_Stored_Settings()
	{
		// Arrange
		ConsoleWindowSettings defaults = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			// No settings file: the scenario under test.
			windowSettings
				.Read<ConsoleWindowSettings>()
				.Returns((ConsoleWindowSettings?)null);

			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Assert
		sut.FontSize
			.Should()
			.Be(defaults.FontSize);

		sut.WordWrap
			.Should()
			.Be(defaults.WordWrap);
	}

	/// <summary>
	/// <see cref="ConsoleViewModel(IAppEnvironment, IConsoleLog, IDirectoryAccessor, IDispatcherAccessor, ILogText, IMessenger, IWindowSettingsStore)" />:
	/// the console starts from its stored font size and word wrap.
	/// </summary>
	[Test]
	public void Constructor_Starts_From_Stored_Font_Size_And_Word_Wrap()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ConsoleWindowSettings settings = new()
			{
				FontSize = 17.0,
				WordWrap = false
			};

			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.Read<ConsoleWindowSettings>()
				.Returns(settings);

			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Assert
		sut.FontSize
			.Should()
			.Be(17.0);

		sut.WordWrap
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.Document" />: records of whole lines keep every line in the log.
	/// </summary>
	[AvaloniaTest]
	public void Document_Keeps_Every_Line_Of_The_Records()
	{
		// Arrange
		ConsoleLog consoleLog = new();

		AvaloniaLogText logText = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterInstance(logText)
				.As<ILogText>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Act
		consoleLog.Write("first\n");

		consoleLog.Write("second\n");

		// Assert
		logText.Document.Text
			.Should()
			.Be("first\nsecond\n");
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.Document" />: the records of the console log reach the log in the order they are
	/// written.
	/// </summary>
	[AvaloniaTest]
	public void Document_Takes_The_Records_In_The_Order_Written()
	{
		// Arrange
		ConsoleLog consoleLog = new();

		AvaloniaLogText logText = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterInstance(logText)
				.As<ILogText>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Act
		consoleLog.Write("first ");

		consoleLog.Write("second ");

		// Assert
		logText.Document.Text
			.Should()
			.Be("first second ");
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.Document" />: the records written before the console opened reach the log too.
	/// </summary>
	[AvaloniaTest]
	public void Document_Takes_The_Records_Written_Before_The_Console()
	{
		// Arrange
		ConsoleLog consoleLog = new();

		AvaloniaLogText logText = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterInstance(logText)
				.As<ILogText>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		consoleLog.Write("before");

		// Act
		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Assert
		logText.Document.Text
			.Should()
			.Be("before");
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.IsPaused" />: a record written while paused waits for the pause to end.
	/// </summary>
	[AvaloniaTest]
	public void IsPaused_Holds_A_Record_Until_It_Is_Resumed()
	{
		// Arrange
		ConsoleLog consoleLog = new();

		AvaloniaLogText logText = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterInstance(logText)
				.As<ILogText>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		sut.IsPaused = true;

		// Act
		consoleLog.Write("while paused");

		// Assert
		logText.Document.Text
			.Should()
			.BeEmpty();

		sut.IsPaused = false;

		logText.Document.Text
			.Should()
			.Be("while paused");
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.IsPaused" />: a record still on its way to the log when the pause begins
	/// waits with the records written after it, in the order they were written.
	/// </summary>
	[AvaloniaTest]
	public void IsPaused_Holds_A_Record_Written_Just_Before_It()
	{
		// Arrange
		List<Action> posted = [];

		ConsoleLog consoleLog = new();

		AvaloniaLogText logText = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

			dispatcher
				.When(x => x.Post(Arg.Any<Action>(), Arg.Any<UiPriority>()))
				.Do(x => posted.Add(x.Arg<Action>()));

			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterInstance(logText)
				.As<ILogText>();

			builder.RegisterInstance(dispatcher);
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		consoleLog.Write("before ");

		sut.IsPaused = true;

		consoleLog.Write("while paused");

		// Act
		posted.ForEach(static x => x());

		// Assert
		logText.Document.Text
			.Should()
			.BeEmpty();

		sut.IsPaused = false;

		logText.Document.Text
			.Should()
			.Be("before while paused");
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.OpenAppDataDirectoryCommand" />: opens the folder the application writes to.
	/// </summary>
	[Test]
	public void OpenAppDataDirectoryCommand_Opens_The_Application_Data_Directory()
	{
		// Arrange
		string directoryPath = TestPath.Combine("Data", "DataOrganizer");

		IDirectoryAccessor directoryAccessor = Substitute.For<IDirectoryAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.AppDataDirectoryPath
				.Returns(directoryPath);

			builder.RegisterInstance(appEnvironment);

			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder.RegisterInstance(directoryAccessor);
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Act
		sut
			.OpenAppDataDirectoryCommand
			.Execute(null);

		// Assert
		directoryAccessor
			.Received(1)
			.OpenDirectory(directoryPath);
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.OpenAppDirectoryCommand" />: opens the folder the application runs from.
	/// </summary>
	[Test]
	public void OpenAppDirectoryCommand_Opens_The_Application_Directory()
	{
		// Arrange
		IDirectoryAccessor directoryAccessor = Substitute.For<IDirectoryAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ConsoleLog>()
				.As<IConsoleLog>();

			builder.RegisterInstance(directoryAccessor);
		});

		ConsoleViewModel sut = mock.Create<ConsoleViewModel>();

		// Act
		sut
			.OpenAppDirectoryCommand
			.Execute(null);

		// Assert
		directoryAccessor
			.Received(1)
			.OpenAppDirectory();
	}
	#endregion
}
