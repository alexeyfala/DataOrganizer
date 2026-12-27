using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Services;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Windows;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.Windows;

/// <summary>
/// Tests of <see cref="ConsoleWindow" /> type.
/// </summary>
[TestFixture]
internal sealed class ConsoleWindowTests
{
	#region Methods
	/// <summary>
	/// <see cref="ConsoleViewModel.ShowContentSearchCommand" />: the keys ask for the content search once, with the text
	/// selected inside one line of the log.
	/// </summary>
	[TestCase(0, null, TestName = "{m}(No selection)")]
	[TestCase(5, "first", TestName = "{m}(One line)")]
	[TestCase(10, null, TestName = "{m}(Two lines)")]
	[AvaloniaTest]
	public void Ctrl_Shift_F_Shows_The_Content_Search_With_The_Selected_Text(int length, string? expected)
	{
		// Arrange
		List<ShowContentSearchMessage> requests = [];

		// The messenger of the application, through which the shown texts reply.
		WeakReferenceMessenger
			.Default
			.Register<ShowContentSearchMessage>(this, (_, message) => requests.Add(message));

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			ConsoleLog consoleLog = new();

			consoleLog.Write("first\nsecond");

			builder.RegisterInstance<IMessenger>(WeakReferenceMessenger.Default);

			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		using ConsoleViewModel viewModel = mock.Create<ConsoleViewModel>();

		ConsoleWindow sut = new(viewModel);

		sut.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.Editor
			.Select(0, length);

		// Act
		sut.PressContentSearchKeys();

		sut.Close();

		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Assert
		requests
			.Should()
			.Equal(new ShowContentSearchMessage(expected));
	}

	/// <summary>
	/// <see cref="ConsoleViewModel.Document" />: the records of the console log reach the editor of the window, which keeps
	/// no undo history of them.
	/// </summary>
	[AvaloniaTest]
	public void Document_Reaches_The_Editor()
	{
		// Arrange
		ConsoleLog consoleLog = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(consoleLog)
				.As<IConsoleLog>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<AvaloniaLogText>()
				.As<ILogText>();
		});

		using ConsoleViewModel viewModel = mock.Create<ConsoleViewModel>();

		ConsoleWindow sut = new(viewModel);

		// Act
		consoleLog.Write("Record");

		// Assert
		TextDocument document = sut
			.Editor
			.Document;

		document.Text
			.Should()
			.Be("Record");

		document.UndoStack.CanUndo
			.Should()
			.BeFalse();
	}
	#endregion
}
