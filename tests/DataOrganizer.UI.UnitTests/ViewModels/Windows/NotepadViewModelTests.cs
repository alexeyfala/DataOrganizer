using Autofac;
using Autofac.Extras.Moq;
using AvaloniaEdit.Document;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.Windows;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.Windows;

/// <summary>
/// Tests of <see cref="NotepadViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: the new tab comes after the open ones and gets selected.
	/// </summary>
	[Test]
	public void AddTabCommand_Adds_A_Selected_Tab_At_The_End()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel first = sut.Tabs[0];

		// Act
		sut
			.AddTabCommand
			.Execute(null);

		// Assert
		sut.Tabs
			.Should()
			.HaveCount(2)
			.And
			.StartWith(first);

		sut.SelectedTab
			.Should()
			.BeSameAs(sut.Tabs[1]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: a new tab gets its file at once, with its empty text, so it comes
	/// back with the notepad even while it is empty.
	/// </summary>
	[Test]
	public void AddTabCommand_Gives_The_New_Tab_Its_File()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		sut
			.AddTabCommand
			.Execute(null);

		// Assert
		textFiles
			.Received(1)
			.Write(sut.Tabs[1].FileName, Arg.Is<byte[]>(x => x.Length == 0));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: a new tab has no text to read, so its encoding is shown at once.
	/// </summary>
	[Test]
	public void AddTabCommand_Shows_The_Encoding_Of_The_New_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		sut
			.AddTabCommand
			.Execute(null);

		// Assert
		sut.Tabs[1].Editor.EncodingName
			.Should()
			.Be("UTF-8");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: a new tab leaves alone the name of a file that no tab shows, such as
	/// the file of a closed text that could not be read, as the file of the new tab is written at once.
	/// </summary>
	[Test]
	public void AddTabCommand_Takes_No_Name_A_File_Of_The_Notepad_Has()
	{
		// Arrange
		using AutoMock namesMock = AutoMock.GetLoose();

		NotepadFileNames fileNames = namesMock.Create<NotepadFileNames>();

		string takenName = fileNames.GetNewName([]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns([fileNames.GetFileName(takenName)]);

			builder.RegisterInstance(fileList);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut
			.AddTabCommand
			.Execute(null);

		// Assert
		sut.Tabs.Select(x => x.Name)
			.Should()
			.NotContain(takenName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: the new tab takes the new name with the smallest number no open tab
	/// has.
	/// </summary>
	[Test]
	public void AddTabCommand_Takes_The_Smallest_Free_New_Name()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// The name of the first tab without its number 1.
		string prefix = sut.Tabs[0].Name[..^1];

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.CloseTabCommand
			.Execute(sut.Tabs[1]);

		// Act
		sut
			.AddTabCommand
			.Execute(null);

		// Assert
		sut.Tabs.Select(x => x.Name)
			.Should()
			.Equal($"{prefix}1", $"{prefix}3", $"{prefix}2");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.AddTabCommand" />: before the tabs are read from the disk, a new tab writes nothing there.
	/// </summary>
	[Test]
	public void AddTabCommand_Writes_No_Tabs_Before_They_Are_Read()
	{
		// Arrange
		INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut
			.AddTabCommand
			.Execute(null);

		// Assert
		settingsStore
			.DidNotReceive()
			.Write(Arg.Any<NotepadViewSettings>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a tab with text is closed only after a question in a dialog of the
	/// notepad that names the tab.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Asks_In_A_Dialog_Of_The_Notepad_Before_Closing_A_Tab_With_Text()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		tab.Editor.Document.AsTextDocument().Text = "Text";

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Is(DialogHostIdentifiers.Notepad));

		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Is<string>(x => x.Contains(tab.Name)),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a tab with nothing but white space closes at once, with no question.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Closes_A_Tab_Of_White_Space_At_Once()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		tab.Editor.Document.AsTextDocument().Text = " \t\r\n";

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		// Assert
		await confirmationPrompt.DidNotReceive().RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Any<string>());

		sut.Tabs
			.Should()
			.NotContain(tab);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a tab with text closes when the answer is yes.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Closes_A_Tab_With_Text_On_Consent()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(
					Arg.Any<string>(),
					Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		tab.Editor.Document.AsTextDocument().Text = "Text";

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		// Assert
		sut.Tabs
			.Should()
			.NotContain(tab);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: the tab goes away and the others stay.
	/// </summary>
	[Test]
	public void CloseTabCommand_Closes_The_Tab()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel tab = sut.Tabs[0];

		NotepadTabViewModel second = sut.Tabs[1];

		// Act
		sut
			.CloseTabCommand
			.Execute(tab);

		// Assert
		sut.Tabs
			.Should()
			.Equal(second);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a text still waiting for a pause in typing is not written once its
	/// tab is closed, so the erased file does not come back.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Drops_The_Pending_Write_Of_The_Tab()
	{
		// Arrange
		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut.LoadTabs();

		NotepadTabViewModel tab = sut.Tabs[1];

		// White space only, so the tab closes with no question.
		tab.Editor.Document.AsTextDocument().Text = " ";

		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		textFiles
			.DidNotReceive()
			.Write(tab.FileName, Arg.Is<byte[]>(x => x.Length > 0));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: before the texts are read from the disk, a closed tab erases
	/// nothing there.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Erases_Nothing_Before_The_Texts_Are_Read()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(sut.Tabs[1]);

		// Assert
		textFiles
			.DidNotReceive()
			.Erase(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: the text of a closed tab is erased from the disk.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Erases_The_Text_Of_The_Tab()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut.LoadTabs();

		NotepadTabViewModel tab = sut.Tabs[1];

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		// Assert
		textFiles
			.Received(1)
			.Erase(tab.FileName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a closed tab is no way back for Ctrl+Tab, in this window and the
	/// next one, since its name may go to a new tab.
	/// </summary>
	[Test]
	public void CloseTabCommand_Forgets_The_Previous_Tab()
	{
		// Arrange
		NotepadSessionState sessionState = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<INotepadSessionState>(sessionState);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut.PreviousTab = sut.Tabs[0];

		// Act
		sut
			.CloseTabCommand
			.Execute(sut.Tabs[0]);

		// Assert
		sut.PreviousTab
			.Should()
			.BeNull();

		sessionState.PreviousTabFileName
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a tab with text stays open when the answer is no.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Keeps_A_Tab_With_Text_On_A_Refusal()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(
					Arg.Any<string>(),
					Arg.Any<string>())
				.Returns(false);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		tab.Editor.Document.AsTextDocument().Text = "Text";

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		// Assert
		sut.Tabs
			.Should()
			.Equal(tab);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: the last tab gives way to a new selected tab with the first new name.
	/// </summary>
	[Test]
	public void CloseTabCommand_Replaces_The_Last_Tab_With_The_First_One()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		string firstName = sut.Tabs[0].Name;

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.CloseTabCommand
			.Execute(sut.Tabs[0]);

		NotepadTabViewModel tab = sut.Tabs[0];

		// Act
		sut
			.CloseTabCommand
			.Execute(tab);

		// Assert
		sut.Tabs.Select(x => x.Name)
			.Should()
			.Equal(firstName);

		sut.SelectedTab
			.Should()
			.BeSameAs(sut.Tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: a closed tab writes its state no more.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Stops_Writing_The_State_Of_The_Tab()
	{
		// Arrange
		INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel tab = sut.Tabs[1];

		await sut
			.CloseTabCommand
			.ExecuteAsync(tab);

		settingsStore.ClearReceivedCalls();

		// Act
		tab.Editor.WordWrap = true;

		// Assert
		settingsStore
			.DidNotReceive()
			.Write(Arg.Any<NotepadViewSettings>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabCommand" />: the tabs are written without the closed one.
	/// </summary>
	[Test]
	public async Task CloseTabCommand_Writes_The_Tabs_Without_The_Closed_One()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel second = sut.Tabs[1];

		// Act
		await sut
			.CloseTabCommand
			.ExecuteAsync(sut.Tabs[0]);

		// Assert
		written[^1].Tabs.Select(x => x.FileName)
			.Should()
			.Equal(second.FileName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: a group with text in several tabs is closed after one question in
	/// a dialog of the notepad.
	/// </summary>
	[Test]
	public async Task CloseTabsCommand_Asks_Once_In_A_Dialog_Of_The_Notepad_When_Tabs_Have_Text()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut.Tabs[0].Editor.Document.AsTextDocument().Text = "First";

		sut.Tabs[1].Editor.Document.AsTextDocument().Text = "Second";

		NotepadTabViewModel[] tabs = [.. sut.Tabs];

		// Act
		await sut
			.CloseTabsCommand
			.ExecuteAsync(tabs);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Is(DialogHostIdentifiers.Notepad));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: a group of tabs without text closes at once, with no question.
	/// </summary>
	[Test]
	public async Task CloseTabsCommand_Closes_Blank_Tabs_At_Once()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.AddTabCommand
			.Execute(null);

		sut.Tabs[1].Editor.Document.AsTextDocument().Text = " \t\r\n";

		NotepadTabViewModel[] tabs = [sut.Tabs[0], sut.Tabs[1]];

		NotepadTabViewModel third = sut.Tabs[2];

		// Act
		await sut
			.CloseTabsCommand
			.ExecuteAsync(tabs);

		// Assert
		await confirmationPrompt.DidNotReceive().RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Any<string>());

		sut.Tabs
			.Should()
			.Equal(third);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: the selected tab of the group closes last, so the others close
	/// without being shown on the way.
	/// </summary>
	[Test]
	public async Task CloseTabsCommand_Closes_The_Selected_Tab_Last()
	{
		// Arrange
		List<NotepadTabViewModel> closed = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.AddTabCommand
			.Execute(null);

		sut.SelectedTab = sut.Tabs[0];

		NotepadTabViewModel[] tabs = [sut.Tabs[0], sut.Tabs[1]];

		sut.Tabs.CollectionChanged += (_, e) => closed.AddRange(e.OldItems?.Cast<NotepadTabViewModel>() ?? []);

		// Act
		await sut
			.CloseTabsCommand
			.ExecuteAsync(tabs);

		// Assert
		closed
			.Should()
			.Equal(tabs[1], tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: a group with text closes when the answer is yes, and the other
	/// tabs stay.
	/// </summary>
	[Test]
	public async Task CloseTabsCommand_Closes_The_Tabs_Of_The_Group_On_Consent()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(
					Arg.Any<string>(),
					Arg.Any<string>())
				.Returns(true);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.AddTabCommand
			.Execute(null);

		sut.Tabs[1].Editor.Document.AsTextDocument().Text = "Text";

		NotepadTabViewModel[] tabs = [sut.Tabs[0], sut.Tabs[1]];

		NotepadTabViewModel third = sut.Tabs[2];

		// Act
		await sut
			.CloseTabsCommand
			.ExecuteAsync(tabs);

		// Assert
		sut.Tabs
			.Should()
			.Equal(third);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: when the answer is no, every tab of the group stays open, the
	/// blank ones too.
	/// </summary>
	[Test]
	public async Task CloseTabsCommand_Keeps_Every_Tab_On_A_Refusal()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			confirmationPrompt
				.RequestYesNoAsync(
					Arg.Any<string>(),
					Arg.Any<string>())
				.Returns(false);

			builder.RegisterInstance(confirmationPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut
			.AddTabCommand
			.Execute(null);

		sut.Tabs[1].Editor.Document.AsTextDocument().Text = "Text";

		NotepadTabViewModel[] tabs = [sut.Tabs[0], sut.Tabs[1]];

		NotepadTabViewModel[] all = [.. sut.Tabs];

		// Act
		await sut
			.CloseTabsCommand
			.ExecuteAsync(tabs);

		// Assert
		sut.Tabs
			.Should()
			.Equal(all);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.CloseTabsCommand" />: closing every tab leaves a new selected tab with the first new name.
	/// </summary>
	[Test]
	public async Task CloseTabsCommand_Replaces_All_Tabs_With_The_First_One()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		string firstName = sut.Tabs[0].Name;

		sut
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel[] tabs = [.. sut.Tabs];

		// Act
		await sut
			.CloseTabsCommand
			.ExecuteAsync(tabs);

		// Assert
		sut.Tabs.Select(x => x.Name)
			.Should()
			.Equal(firstName);

		sut.SelectedTab
			.Should()
			.BeSameAs(sut.Tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel(IAppEnvironment, IConfirmationPrompt, IDirectoryAccessor, IDispatcherAccessor, IDocumentEncodingSwitcher, IDocumentTextFactory, IMainWindowActivator, IMessenger, INotepadFileList, INotepadFileNames, INotepadSessionState, INotepadSettingsStore, INotepadTexts, ISyntaxRegistry, ITaskExceptionHandler, ITextInputPrompt)" />:
	/// the notepad opens with one selected tab with the first new name, its file named after it.
	/// </summary>
	[Test]
	public void Constructor_Opens_The_First_Tab()
	{
		// Arrange
		using AutoMock namesMock = AutoMock.GetLoose();

		NotepadFileNames fileNames = namesMock.Create<NotepadFileNames>();

		string firstName = fileNames.GetNewName([]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		// Act
		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Assert
		sut.Tabs.Select(x => new { x.Name, x.FileName })
			.Should()
			.Equal(new { Name = firstName, FileName = fileNames.GetFileName(firstName) });

		sut.SelectedTab
			.Should()
			.BeSameAs(sut.Tabs[0]);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: a state that an editor reports after the close is not written.
	/// </summary>
	[Test]
	public void Dispose_Stops_Writing_The_Tabs()
	{
		// Arrange
		INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.Dispose();

		settingsStore.ClearReceivedCalls();

		// Act
		sut.Tabs[0].Editor.WordWrap = true;

		// Assert
		settingsStore
			.DidNotReceive()
			.Write(Arg.Any<NotepadViewSettings>());
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: closing the notepad writes its tabs once more, each with its file,
	/// the state of its editor with the encoding of its text, and its split.
	/// </summary>
	[Test]
	public void Dispose_Writes_The_Tabs_With_Their_State()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel tab = sut.Tabs[0];

		tab.Editor.FontSize = 20.0;

		tab.Editor.IsSplit = true;

		tab.Editor.SplitShare = 0.3;

		tab.Editor.WordWrap = true;

		NotepadViewSettings expected = new()
		{
			SelectedTabFileName = sut.Tabs[1].FileName,
			Tabs =
			[
				new()
				{
					EditorState = new FileEditorState
					{
						Encoding = Encoding.Unicode.WebName,
						FontSize = 20.0,
						WordWrap = true
					},
					FileName = "notes.txt",
					Split = 0.3
				},
				new()
				{
					EditorState = new FileEditorState
					{
						Encoding = Encoding.UTF8.WebName,
						FontSize = 14.0
					},
					FileName = sut.Tabs[1].FileName,
					Split = null
				}
			]
		};

		written.Clear();

		// Act
		sut.Dispose();

		// Assert
		written
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeEquivalentTo(
				expected,
				options => options
					.ComparingByMembers<FileEditorState>()
					.WithStrictOrdering());
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: closing the notepad writes the texts that still wait for a pause in
	/// typing.
	/// </summary>
	[Test]
	public void Dispose_Writes_The_Texts_Waiting_For_A_Pause()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			// A text kept on the disk, which is read rather than written anew.
			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.Tabs[0].Editor.Document.AsTextDocument().Text = "Text";

		// Act
		sut.Dispose();

		// Assert
		textFiles.Received(1).Write(
			"notes.txt",
			Arg.Is<byte[]>(x => x.SequenceEqual(Encoding.UTF8.GetBytes("Text"))));
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: another encoding reads the text of the tab again from the same bytes.
	/// </summary>
	[Test]
	public void Encoding_Reads_The_Text_Again_In_The_Chosen_Encoding()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		tab.Editor.Document.AsTextDocument().Text = "Text";

		// Act
		tab.Editor.Encoding = Encoding
			.Unicode
			.WebName;

		// Assert
		tab.Editor.Document.Text
			.Should()
			.Be(Encoding.Unicode.GetString(Encoding.UTF8.GetBytes("Text")));
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: an encoding that cannot read the text is refused with a warning in the
	/// notepad.
	/// </summary>
	[Test]
	public void Encoding_Tells_In_The_Notepad_Why_The_Choice_Cannot_Read_The_Text()
	{
		// Arrange
		INotificationService notification = Substitute.For<INotificationService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(notification);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		// Three bytes in UTF-8, which UTF-16 cannot read.
		tab.Editor.Document.AsTextDocument().Text = "Tex";

		// Act
		tab.Editor.Encoding = Encoding
			.Unicode
			.WebName;

		// Assert
		notification
			.Received(1)
			.ShowWarningSnackbar(Arg.Any<string>(), Arg.Is(SnackbarHostIdentifiers.Notepad));
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: a choice that cannot read the text never reaches the settings, which
	/// name only the encoding the text is in: here UTF-16 for an odd number of bytes.
	/// </summary>
	[Test]
	public void Encoding_Writes_No_Refused_Choice()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Tex"));

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		sut.Tabs[0].Editor.Encoding = Encoding
			.Unicode
			.WebName;

		// Assert
		written.Select(x => x.Tabs[0].EditorState?.Encoding)
			.Should()
			.NotBeEmpty()
			.And
			.NotContain(Encoding.Unicode.WebName);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: the chosen encoding is written to the settings at once, before any text
	/// in it.
	/// </summary>
	[Test]
	public void Encoding_Writes_The_Chosen_Encoding_At_Once()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		sut.Tabs[0].Editor.Encoding = Encoding
			.Unicode
			.WebName;

		// Assert
		written[^1].Tabs[0].EditorState!.Value.Encoding
			.Should()
			.Be(Encoding.Unicode.WebName);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: the text read again goes back to the disk in the same bytes.
	/// </summary>
	[Test]
	public void Encoding_Writes_The_Text_In_The_Same_Bytes()
	{
		// Arrange
		byte[] expected = Encoding
			.UTF8
			.GetBytes("Text");

		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<DocumentEncodingSwitcher>()
				.As<IDocumentEncodingSwitcher>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.Tabs[0].Editor.Encoding = Encoding
			.Unicode
			.WebName;

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		textFiles.Received(1).Write(
			"notes.txt",
			Arg.Is<byte[]>(x => x.SequenceEqual(expected)));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: settings that name no text on the disk, settings that cannot be read and
	/// settings of a text listed before give no tab, and the first settings of a text are the ones it keeps.
	/// </summary>
	[Test]
	public void LoadTabs_Drops_The_Settings_Without_A_Text_Of_Their_Own()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = null,
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "gone.txt",
					Split = null
				},
				null!,
				new()
				{
					EditorState = null,
					FileName = "b.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "b.txt",
					Split = 0.3
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => new { x.FileName, x.Editor.IsSplit })
			.Should()
			.Equal(new { FileName = "b.txt", IsSplit = false }, new { FileName = "a.txt", IsSplit = false });
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: without texts on the disk the first tab gets its file, as any new tab does.
	/// </summary>
	[Test]
	public void LoadTabs_Gives_The_First_Tab_Its_File_Without_Texts()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		textFiles
			.Received(1)
			.Write(sut.Tabs[0].FileName, Arg.Is<byte[]>(x => x.Length == 0));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: the settings of a file go to the text of the very same name before one
	/// whose name differs only in case, as on a file system that tells them apart.
	/// </summary>
	[Test]
	public void LoadTabs_Gives_The_Settings_To_The_Text_Of_The_Same_Name_First()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = null,
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "Notes.txt",
					Split = 0.3
				},
				new()
				{
					EditorState = null,
					FileName = "notes.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt", "Notes.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => new { x.FileName, x.Editor.IsSplit })
			.Should()
			.Equal(new { FileName = "Notes.txt", IsSplit = true }, new { FileName = "notes.txt", IsSplit = false });
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: without texts on the disk the first tab stays open, whatever the settings
	/// name.
	/// </summary>
	[Test]
	public void LoadTabs_Keeps_The_First_Tab_Without_Texts()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "gone.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "gone.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel first = sut.Tabs[0];

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs
			.Should()
			.Equal(first);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a text renamed outside the app in another case keeps its place and the
	/// state of its tab.
	/// </summary>
	[Test]
	public void LoadTabs_Keeps_The_Settings_Of_A_Text_Renamed_In_Another_Case()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = null,
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "notes.txt",
					Split = 0.3
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "Notes.TXT"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => new { x.FileName, x.Editor.IsSplit })
			.Should()
			.Equal(new { FileName = "Notes.TXT", IsSplit = true }, new { FileName = "a.txt", IsSplit = false });
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a tab is named after its file, without the extension and the white space
	/// at the edges.
	/// </summary>
	[Test]
	public void LoadTabs_Names_The_Tabs_After_Their_Files()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt", "plan .txt"]);

			builder.RegisterInstance(fileList);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => new { x.Name, x.FileName })
			.Should()
			.Equal(new { Name = "notes", FileName = "notes.txt" }, new { Name = "plan", FileName = "plan .txt" });
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: the texts take the place of the open tabs, in the order of their settings.
	/// </summary>
	[Test]
	public void LoadTabs_Opens_The_Texts_In_The_Order_Of_Their_Settings()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "c.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "c.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "a.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "b.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt", "c.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => x.FileName)
			.Should()
			.Equal("c.txt", "a.txt", "b.txt");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: texts that no settings list, as after a crash or a copy into the folder,
	/// open in tabs at the end, in alphabetical order.
	/// </summary>
	[Test]
	public void LoadTabs_Opens_The_Texts_Without_Settings_Last_In_Alphabetical_Order()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "b.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "b.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["d.txt", "b.txt", "C.txt", "a.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => x.FileName)
			.Should()
			.Equal("b.txt", "a.txt", "C.txt", "d.txt");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: each change puts the write off, so nothing is written while typing goes
	/// on.
	/// </summary>
	[Test]
	public void LoadTabs_Puts_A_Write_Off_While_Typing_Goes_On()
	{
		// Arrange
		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			// A text kept on the disk, which is read rather than written anew.
			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		TextDocument document = sut
			.Tabs[0]
			.Editor
			.Document
			.AsTextDocument();

		document.Insert(0, "a");

		time.Advance(TypingPause.Delay / 2.0);

		document.Insert(1, "b");

		// Act
		time.Advance(TypingPause.Delay / 2.0);

		// Assert
		textFiles
			.DidNotReceive()
			.Write(Arg.Any<string>(), Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a text is read in the encoding saved with its tab.
	/// </summary>
	[Test]
	public void LoadTabs_Reads_A_Text_In_The_Saved_Encoding()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "notes.txt",
			Tabs =
			[
				new()
				{
					EditorState = new FileEditorState
					{
						Encoding = Encoding.Unicode.WebName
					},
					FileName = "notes.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			settingsStore
				.Read()
				.Returns(settings);

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			// UTF-16 without a mark, which UTF-8 would read with a null character after each letter.
			textFiles
				.Read("notes.txt")
				.Returns(Encoding.Unicode.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor.Document.Text
			.Should()
			.Be("Text");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a text with a null character, which a guess of the encoding would take for
	/// binary data, is read in UTF-8.
	/// </summary>
	[Test]
	public void LoadTabs_Reads_A_Text_With_A_Null_Character()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("A\0B"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor.Document.Text
			.Should()
			.Be("A\0B");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: every tab gets the text of its file.
	/// </summary>
	[Test]
	public void LoadTabs_Reads_The_Texts_Of_The_Tabs()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["b.txt", "a.txt"]);

			textFiles
				.Read("a.txt")
				.Returns(Encoding.UTF8.GetBytes("First"));

			textFiles
				.Read("b.txt")
				.Returns(Encoding.UTF8.GetBytes("Second"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs.Select(x => x.Editor.Document.Text)
			.Should()
			.Equal("First", "Second");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: Ctrl+Tab gets back the tab whose file is kept for the session.
	/// </summary>
	[Test]
	public void LoadTabs_Restores_The_Previous_Tab_From_The_Session_State()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "a.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "c.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "a.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "b.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			NotepadSessionState sessionState = new()
			{
				PreviousTabFileName = "c.txt"
			};

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt", "c.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance<INotepadSessionState>(sessionState);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.PreviousTab
			.Should()
			.BeSameAs(sut.Tabs[0]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: the saved tabs get back the state of their editors and their splits.
	/// </summary>
	[Test]
	public void LoadTabs_Restores_The_State_Of_The_Tabs()
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "notes.txt",
			Tabs =
			[
				new()
				{
					EditorState = new FileEditorState
					{
						FontSize = 20.0,
						WordWrap = true
					},
					FileName = "notes.txt",
					Split = 0.3
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor
			.Should()
			.BeEquivalentTo(new
			{
				FontSize = 20.0,
				IsSplit = true,
				SplitShare = 0.3,
				WordWrap = true
			});
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: the saved tab gets selected, in any case of the name of its file, or the
	/// first one when no tab has its file.
	/// </summary>
	[Test]
	[TestCase("a.txt", 1)]
	[TestCase("A.TXT", 1)]
	[TestCase("gone.txt", 0)]
	public void LoadTabs_Selects_The_Saved_Tab_Or_The_First_One(string saved, int expectedIndex)
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = saved,
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "c.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "a.txt",
					Split = null
				},
				new()
				{
					EditorState = null,
					FileName = "b.txt",
					Split = null
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt", "c.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.SelectedTab
			.Should()
			.BeSameAs(sut.Tabs[expectedIndex]);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a tab whose text cannot be read shows no encoding, so none can be chosen
	/// for it.
	/// </summary>
	[Test]
	public void LoadTabs_Shows_No_Encoding_For_A_Text_That_Cannot_Be_Read()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns((byte[]?)null);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor.EncodingName
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: each tab shows the encoding its text is read in.
	/// </summary>
	[Test]
	public void LoadTabs_Shows_The_Encoding_Of_Each_Text()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor.EncodingName
			.Should()
			.Be("UTF-16 LE BOM");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a text that its encoding could not hold shows UTF-8 once it is written in
	/// it.
	/// </summary>
	[Test]
	public void LoadTabs_Shows_Utf8_Once_A_Text_Is_Kept_In_It()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// A lone surrogate, which UTF-16 cannot hold either.
		sut
			.Tabs[0]
			.Editor
			.Document
			.AsTextDocument()
			.Insert(4, "\uD800");

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		sut.Tabs[0].Editor.Encoding
			.Should()
			.Be(Encoding.UTF8.WebName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a saved share of the split that is not strictly between 0 and 1 splits the
	/// tab in the middle.
	/// </summary>
	[Test]
	[TestCase(0.0)]
	[TestCase(1.0)]
	[TestCase(1.5)]
	[TestCase(double.PositiveInfinity)]
	public void LoadTabs_Splits_A_Tab_In_The_Middle_For_A_Share_Outside_Zero_And_One(double split)
	{
		// Arrange
		NotepadViewSettings settings = new()
		{
			SelectedTabFileName = "notes.txt",
			Tabs =
			[
				new()
				{
					EditorState = null,
					FileName = "notes.txt",
					Split = split
				}
			]
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			settingsStore
				.Read()
				.Returns(settings);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor.IsSplit
			.Should()
			.BeTrue();

		sut.Tabs[0].Editor.SplitShare
			.Should()
			.Be(0.5);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: undo starts from the text as it was read, not from an empty tab.
	/// </summary>
	[Test]
	public void LoadTabs_Starts_The_Undo_From_The_Read_Text()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		sut.Tabs[0].Editor.Document.AsTextDocument().UndoStack.CanUndo
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a changed text is written to the disk once typing pauses.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_A_Changed_Text_After_A_Pause_In_Typing()
	{
		// Arrange
		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			// A text kept on the disk, which is read rather than written anew.
			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.Tabs[0].Editor.Document.AsTextDocument().Text = "Text";

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		textFiles.Received(1).Write(
			"notes.txt",
			Arg.Is<byte[]>(x => x.SequenceEqual(Encoding.UTF8.GetBytes("Text"))));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: reading the tabs is not a change, so their settings are not written until
	/// a tab changes.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_No_Settings_Until_A_Tab_Changes()
	{
		// Arrange
		INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		sut.LoadTabs();

		// Assert
		settingsStore
			.DidNotReceive()
			.Write(Arg.Any<NotepadViewSettings>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a tab whose text cannot be read writes nothing, even when its document
	/// changes.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_Nothing_For_A_Text_That_Cannot_Be_Read()
	{
		// Arrange
		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns((byte[]?)null);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.Tabs[0].Editor.Document.AsTextDocument().Text = "Text";

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		sut.Tabs[0].IsReadOnly
			.Should()
			.BeTrue();

		textFiles
			.DidNotReceiveWithAnyArgs()
			.Write(default!, default!);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: reading the texts is not a change, so nothing goes back to the disk
	/// until a text changes.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_Nothing_Until_A_Text_Changes()
	{
		// Arrange
		FakeTimeProvider time = new();

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		textFiles
			.DidNotReceive()
			.Write(Arg.Any<string>(), Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: when a text switches to UTF-8, the settings name UTF-8 before the text is
	/// written in it.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_The_Switch_To_Utf8_Before_The_Text()
	{
		// Arrange
		FakeTimeProvider time = new();

		string? writtenEncoding = null;

		string? encodingAtTextWrite = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			byte[] contents = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Text")];

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["notes.txt"]);

			textFiles
				.Read("notes.txt")
				.Returns(contents);

			settingsStore.Write(Arg.Do<NotepadViewSettings>(x => writtenEncoding = x.Tabs[0].EditorState?.Encoding));

			// The encoding that the settings name when the text is written.
			textFiles.Write("notes.txt", Arg.Do<byte[]>(_ => encodingAtTextWrite = writtenEncoding));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<TypingPauseFactory>()
				.As<ITypingPauseFactory>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// A lone surrogate, which UTF-16 cannot hold either.
		sut
			.Tabs[0]
			.Editor
			.Document
			.AsTextDocument()
			.Insert(4, "\uD800");

		// Act
		time.Advance(TypingPause.Delay);

		// Assert
		encodingAtTextWrite
			.Should()
			.Be(Encoding.UTF8.WebName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: from then on a change of a tab, such as of the state of its editor, is
	/// written with the tabs.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_The_Tabs_When_A_Tab_Changes()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		sut.Tabs[0].Editor.WordWrap = true;

		// Assert
		written[^1].Tabs[0].EditorState!.Value.WordWrap
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.LoadTabs" />: a new name of the file of a tab, as after a rename, writes the tabs
	/// with it.
	/// </summary>
	[Test]
	public void LoadTabs_Writes_The_Tabs_When_The_File_Of_A_Tab_Changes()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		// Act
		sut.Tabs[0].FileName = "plan.txt";

		// Assert
		written[^1].Tabs[0].FileName
			.Should()
			.Be("plan.txt");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.PreviousTab" />: the file of the tab is kept for the session.
	/// </summary>
	[Test]
	public void PreviousTab_Is_Written_To_The_Session_State()
	{
		// Arrange
		NotepadSessionState sessionState = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<INotepadSessionState>(sessionState);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		// Act
		sut.PreviousTab = sut.Tabs[1];

		// Assert
		sessionState.PreviousTabFileName
			.Should()
			.Be(sut.Tabs[1].FileName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.RenameTabCommand" />: the name is asked in a dialog of the notepad, headed by the rename of
	/// the tab, that starts from the header of the tab.
	/// </summary>
	[Test]
	public async Task RenameTabCommand_Asks_For_The_Name_In_A_Dialog_Of_The_Notepad()
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(textInputPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		// Act
		await sut
			.RenameTabCommand
			.ExecuteAsync(tab);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.DialogHostIdentifier == DialogHostIdentifiers.Notepad));

		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.Key == tab.Name));

		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.Header != null && x.Header.EndsWith(QuoteBuilder.Build(tab.Name))));
	}

	/// <summary>
	/// <see cref="NotepadViewModel.RenameTabCommand" />: the dialog refuses the name of another tab and takes the name of
	/// the tab itself.
	/// </summary>
	[Test]
	public async Task RenameTabCommand_Checks_The_Name_Against_The_Other_Tabs()
	{
		// Arrange
		KeyValueInputParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			appEnvironment
				.NotepadDirectoryPath
				.Returns(TestPath.Combine("notepad"));

			// The dialog is closed without a name.
			textInputPrompt
				.RequestKeyValueInputAsync(
					Arg.Do<KeyValueInputParameters>(x => parameters = x))
				.Returns((KeyValueInput?)null);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(textInputPrompt);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		NotepadTabViewModel tab = sut.Tabs[0];

		// Act
		await sut
			.RenameTabCommand
			.ExecuteAsync(tab);

		// Assert
		parameters!.KeyValidator!(sut.Tabs[1].Name)
			.Should()
			.NotBeNull();

		parameters!.KeyValidator!(tab.Name)
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NotepadViewModel.RenameTabCommand" />: a dialog closed without a name leaves the tab and its file alone.
	/// </summary>
	[Test]
	public async Task RenameTabCommand_Keeps_The_Name_When_The_Dialog_Is_Cancelled()
	{
		// Arrange
		INotepadTexts texts = Substitute.For<INotepadTexts>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestKeyValueInputAsync(
					Arg.Any<KeyValueInputParameters>())
				.Returns((KeyValueInput?)null);

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(texts);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		// Act
		await sut
			.RenameTabCommand
			.ExecuteAsync(sut.Tabs[0]);

		// Assert
		texts
			.DidNotReceiveWithAnyArgs()
			.Rename(default!, default!);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.RenameTabCommand" />: a renamed tab that is the way back of Ctrl+Tab stays so for the
	/// session, by the new name of its file.
	/// </summary>
	[Test]
	public async Task RenameTabCommand_Keeps_The_Previous_Tab_For_The_Session()
	{
		// Arrange
		NotepadSessionState sessionState = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textFiles
				.Rename(Arg.Any<string>(), "plan.txt")
				.Returns(true);

			textInputPrompt
				.RequestKeyValueInputAsync(
					Arg.Any<KeyValueInputParameters>())
				.Returns(new KeyValueInput
				{
					Key = "plan"
				});

			builder.RegisterInstance<INotepadSessionState>(sessionState);

			builder.RegisterInstance(textFiles);

			builder.RegisterInstance(textInputPrompt);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut
			.AddTabCommand
			.Execute(null);

		sut.PreviousTab = sut.Tabs[0];

		// Act
		await sut
			.RenameTabCommand
			.ExecuteAsync(sut.Tabs[0]);

		// Assert
		sessionState.PreviousTabFileName
			.Should()
			.Be("plan.txt");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.RenameTabCommand" />: the entered name goes to the tab and to the file of its text.
	/// </summary>
	[Test]
	public async Task RenameTabCommand_Renames_The_Tab_With_Its_File()
	{
		// Arrange
		INotepadTexts texts = Substitute.For<INotepadTexts>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestKeyValueInputAsync(
					Arg.Any<KeyValueInputParameters>())
				.Returns(new KeyValueInput
				{
					Key = "Notes"
				});

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(texts);

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		NotepadTabViewModel tab = sut.Tabs[0];

		// Act
		await sut
			.RenameTabCommand
			.ExecuteAsync(tab);

		// Assert
		texts
			.Received(1)
			.Rename(tab, "Notes");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: the file of the selected tab is written with the tabs.
	/// </summary>
	[Test]
	public void SelectedTab_Is_Written_With_The_Tabs()
	{
		// Arrange
		List<NotepadViewSettings> written = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadSettingsStore settingsStore = Substitute.For<INotepadSettingsStore>();

			settingsStore.Write(Arg.Do<NotepadViewSettings>(written.Add));

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut
			.AddTabCommand
			.Execute(null);

		// Act
		sut.SelectedTab = sut.Tabs[0];

		// Assert
		written[^1].SelectedTabFileName
			.Should()
			.Be(sut.Tabs[0].FileName);
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: a tab whose file could not be opened gets its text once a later choice
	/// of the tab finds the file open.
	/// </summary>
	[Test]
	public void SelectedTab_Opens_A_File_That_Could_Not_Be_Opened_Before()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt"]);

			// The file of the second tab opens on the second try only.
			textFiles
				.Read("b.txt")
				.Returns((byte[]?)null, Encoding.UTF8.GetBytes("Text"));

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		NotepadTabViewModel tab = sut.Tabs[1];

		// Act
		sut.SelectedTab = tab;

		// Assert
		tab.IsReadOnly
			.Should()
			.BeFalse();

		tab.Editor.Document.Text
			.Should()
			.Be("Text");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: once the notepad closes, a choice of a tab reads nothing, as the window
	/// may still change it on its way.
	/// </summary>
	[Test]
	public void SelectedTab_Reads_Nothing_Again_After_The_Notepad_Closes()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt"]);

			textFiles
				.Read("b.txt")
				.Returns((byte[]?)null);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.Dispose();

		// Act
		sut.SelectedTab = sut.Tabs[1];

		// Assert
		textFiles
			.Received(1)
			.Read("b.txt");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: a tab chosen for a moment, as by a window that opens, reads nothing,
	/// as the try waits until the choice settles.
	/// </summary>
	[Test]
	public void SelectedTab_Reads_Nothing_For_A_Tab_Chosen_For_A_Moment()
	{
		// Arrange
		List<Action> posted = [];

		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			// The posted work waits here until the test runs it.
			dispatcher.Post(Arg.Do<Action>(posted.Add), Arg.Any<UiPriority>());

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt"]);

			textFiles
				.Read("b.txt")
				.Returns((byte[]?)null);

			builder.RegisterInstance(dispatcher);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.SelectedTab = sut.Tabs[1];

		sut.SelectedTab = sut.Tabs[0];

		// Act
		foreach (Action action in posted.ToArray())
		{
			action();
		}

		// Assert
		textFiles
			.Received(1)
			.Read("b.txt");
	}

	/// <summary>
	/// <see cref="NotepadViewModel.SelectedTab" />: a file that cannot be opened is tried again each time its tab is
	/// chosen.
	/// </summary>
	[Test]
	public void SelectedTab_Tries_The_File_Again_Each_Time_Its_Tab_Is_Chosen()
	{
		// Arrange
		INotepadTextFiles textFiles = Substitute.For<INotepadTextFiles>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			INotepadFileList fileList = Substitute.For<INotepadFileList>();

			fileList
				.FindFileNames()
				.Returns(["a.txt", "b.txt"]);

			textFiles
				.Read("b.txt")
				.Returns((byte[]?)null);

			builder.RegisterInstance(fileList);

			builder.RegisterInstance(textFiles);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<NotepadTexts>()
				.As<INotepadTexts>();

			builder
				.RegisterType<DocumentTextFactory>()
				.As<IDocumentTextFactory>();

			builder
				.RegisterType<NotepadFileNames>()
				.As<INotepadFileNames>();
		});

		NotepadViewModel sut = mock.Create<NotepadViewModel>();

		sut.LoadTabs();

		sut.SelectedTab = sut.Tabs[1];

		sut.SelectedTab = sut.Tabs[0];

		// Act
		sut.SelectedTab = sut.Tabs[1];

		// Assert
		textFiles
			.Received(3)
			.Read("b.txt");
	}
	#endregion
}
