using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Messages;
using DataOrganizer.Documents.Notes.Messages;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Services;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.Notifications.Messages;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.ViewModels.ContentSearch;
using DataOrganizer.Workflows.AppLifecycle.Services;
using DataOrganizer.Workflows.HierarchyScenarios.Messages;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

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
	/// <see cref="ContentSearchViewModel.Clear" />: the results are forgotten and the running search is stopped.
	/// </summary>
	[Test]
	public async Task Clear_Forgets_The_Results_And_Stops_The_Search()
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Act
		sut.Clear();

		// Assert
		runner
			.Received(1)
			.Cancel();

		sut.IsSearching
			.Should()
			.BeFalse();

		sut.Results.Rows
			.Should()
			.BeEmpty();

		sut.Results.Totals
			.Should()
			.BeNull();

		sut.Results.Query
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Clear" />: the text selected in a decrypted file leaves the search box together
	/// with the file, the text of a plain file stays.
	/// </summary>
	[TestCase(EncryptionStatus.Decrypted, null)]
	[TestCase(EncryptionStatus.None, "selected")]
	public void Clear_Takes_Out_The_Text_Of_A_Decrypted_File(EncryptionStatus status, string? expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: status);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			StrongReferenceMessenger messenger = new();

			messenger.Register<SelectedTextMessage>(this, (_, message) => message.Reply(new SelectedText("selected", file.Id)));

			WorkSession session = new();

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut
			.ShowCommand
			.Execute(null);

		// Act
		sut.Clear();

		// Assert
		sut.Text
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ClearResultsCommand" />: the running search is stopped, its results are forgotten and
	/// the text of the search box stays.
	/// </summary>
	[Test]
	public async Task ClearResultsCommand_Stops_The_Search_And_Keeps_The_Text()
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Act
		sut
			.ClearResultsCommand
			.Execute(null);

		// Assert
		runner
			.Received(1)
			.Cancel();

		sut.Results.Rows
			.Should()
			.BeEmpty();

		sut.Results.Totals
			.Should()
			.BeNull();

		sut.Text
			.Should()
			.Be("needle");
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel" />: without stored settings the panel has its default height.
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
	/// <see cref="ContentSearchViewModel" />: a stored height comes back, one that cannot size a view gives way to the
	/// default one.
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
	/// <see cref="ContentSearchViewModel" />: the stored parameters of the search come back.
	/// </summary>
	[TestCase(true, false)]
	[TestCase(false, true)]
	public void Constructor_Takes_The_Stored_Parameters(bool matchCase, bool wholeWord)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.Read<ContentSearchViewSettings>()
				.Returns(new ContentSearchViewSettings
				{
					MatchCase = matchCase,
					WholeWord = wholeWord
				});

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Assert
		sut.MatchCase
			.Should()
			.Be(matchCase);

		sut.WholeWord
			.Should()
			.Be(wholeWord);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel" />: the stored scopes come back, and settings without any of them search the files.
	/// </summary>
	[TestCase(true, true, false, true)]
	[TestCase(false, true, false, false)]
	[TestCase(false, false, true, false)]
	[TestCase(false, false, false, true)]
	public void Constructor_Takes_The_Stored_Scopes(
		bool storedFiles,
		bool storedDatasets,
		bool storedNotes,
		bool expectedFiles)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

			windowSettings
				.Read<ContentSearchViewSettings>()
				.Returns(new ContentSearchViewSettings
				{
					SearchDatasets = storedDatasets,
					SearchFiles = storedFiles,
					SearchNotes = storedNotes
				});

			builder.RegisterInstance(windowSettings);
		});

		// Act
		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Assert
		sut.SearchDatasets
			.Should()
			.Be(storedDatasets);

		sut.SearchFiles
			.Should()
			.Be(expectedFiles);

		sut.SearchNotes
			.Should()
			.Be(storedNotes);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the end of the window cancels the running search.
	/// </summary>
	[Test]
	public async Task Dispose_Cancels_The_Running_Search()
	{
		// Arrange
		IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Act
		sut.Dispose();

		// Assert
		runner
			.Received(1)
			.Cancel();
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the end of the window ends the commands of the found records.
	/// </summary>
	[Test]
	public void Dispose_Ends_The_Commands_Of_The_Records()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Act
		sut.Dispose();

		// Assert
		sut.RecordCommands.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the end of the window keeps the scopes chosen by the chips.
	/// </summary>
	[TestCase(true, false)]
	[TestCase(false, false)]
	[TestCase(false, true)]
	public void Dispose_Saves_The_Scopes(bool searchFiles, bool searchNotes)
	{
		// Arrange
		IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(windowSettings));

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		if (!searchFiles)
		{
			sut
				.ToggleFilesCommand
				.Execute(null);
		}

		if (!searchNotes)
		{
			sut
				.ToggleNotesCommand
				.Execute(null);
		}

		// Act
		sut.Dispose();

		// Assert
		windowSettings
			.Received(1)
			.Write(Arg.Is<ContentSearchViewSettings>(x => x.SearchDatasets && x.SearchFiles == searchFiles && x.SearchNotes == searchNotes));
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the end of the window keeps the height of the panel and the parameters of
	/// the search.
	/// </summary>
	[TestCase(true, false)]
	[TestCase(false, true)]
	public void Dispose_Saves_The_Settings(bool matchCase, bool wholeWord)
	{
		// Arrange
		IWindowSettingsStore windowSettings = Substitute.For<IWindowSettingsStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(windowSettings));

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Height = 312.5;

		sut.MatchCase = matchCase;

		sut.WholeWord = wholeWord;

		// Act
		sut.Dispose();

		// Assert
		windowSettings
			.Received(1)
			.Write(Arg.Is<ContentSearchViewSettings>(x => x.Height == 312.5 && x.MatchCase == matchCase && x.WholeWord == wholeWord));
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
	/// <see cref="ContentSearchViewModel.HideCommand" />: a value opened in the results is hidden with the panel, and opens
	/// again only in an open one.
	/// </summary>
	[Test]
	public async Task HideCommand_Hides_The_Opened_Values()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("needle");

			builder.RegisterInstance(hiddenValueReader);
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.ShowWithText(null);

		sut
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		sut
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				matches: [SearchResultFactory.CreateRecordMatch(value: null)])));

		RecordRowViewModelBase row = sut
			.Results
			.Rows
			.OfType<RecordRowViewModelBase>()
			.Single();

		await sut
			.RecordCommands
			.ToggleValueCommand
			.ExecuteAsync(row);

		string? opened = row.Value;

		// Act
		sut
			.HideCommand
			.Execute(null);

		// Assert
		opened
			.Should()
			.Be("needle");

		row.Value
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.HideCommand" />: the closed panel stops the search and keeps what it has found.
	/// </summary>
	[Test]
	public async Task HideCommand_Stops_The_Search_And_Keeps_The_Results()
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.ShowWithText(new SelectedText("needle", ObjectId: null));

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Act
		sut
			.HideCommand
			.Execute(null);

		// Assert
		runner
			.Received(1)
			.Cancel();

		sut.Results.Rows
			.Should()
			.HaveCount(2);

		sut.Results.Totals!.State
			.Should()
			.Be(ContentSearchState.Cancelled);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: a match opens by the query it was found with, not by the text
	/// typed since, and the row of its file opens nothing.
	/// </summary>
	[Test]
	public async Task OpenMatchCommand_Opens_A_Match_By_The_Query_Of_The_Search()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		Action<ContentSearchReport>? report = null;

		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(matchOpener);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		ObjectSearchResult result = SearchResultFactory.CreateObjectSearchResult(file, matchCount: 2);

		report!(SearchResultFactory.CreateContentSearchReport(results: result));

		sut.Text = "typed since";

		// Act
		foreach (ContentSearchRowViewModelBase row in sut.Results.Rows.Take(2))
		{
			sut
				.OpenMatchCommand
				.Execute(row);
		}

		// Assert
		matchOpener.ReceivedCalls()
			.Should()
			.ContainSingle();

		matchOpener
			.Received(1)
			.Open(file, EditorTargetFactory.CreateTextTarget(TextQueryFactory.CreateTextQuery()));
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: a match does not open while an action such as an import goes on.
	/// </summary>
	[Test]
	public void OpenMatchCommand_Waits_For_The_End_Of_An_Action()
	{
		// Arrange
		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(matchOpener);
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		sut
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		sut.Receive(new ShowProgressBarMessage(true));

		// Act
		sut
			.OpenMatchCommand
			.Execute(sut.Results.Rows[1]);

		// Assert
		matchOpener
			.DidNotReceiveWithAnyArgs()
			.Open(default!, default!);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(DatasetValuesHiddenMessage)" />: a value hidden in the editor is hidden in the
	/// results at once, while the panel is closed too.
	/// </summary>
	[Test]
	public void Receive_DatasetValuesHidden_Hides_The_Found_Values()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<StrongReferenceMessenger>()
			.As<IMessenger>());

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		sut
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				dataset,
				matches: [SearchResultFactory.CreateRecordMatch(key: null)])));

		ValueRecord record = new()
		{
			IsHidden = true,
			Value = "needle"
		};

		// Act
		sut.Receive(new DatasetValuesHiddenMessage(dataset.Id, [record]));

		// Assert
		sut.IsOpen
			.Should()
			.BeFalse();

		sut.Results.Rows.OfType<ValueRowViewModel>().Select(static x => x.IsHidden)
			.Should()
			.Equal(true);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(FileContentsEditedMessage)" />: a file edited after the search is marked,
	/// on the UI thread only.
	/// </summary>
	[Test]
	public async Task Receive_FileContentsEdited_Marks_The_File()
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		FileDto file = ItemDtoFactory.CreateFileDto();

		List<Action> posted = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

			dispatcher.Post(Arg.Do<Action>(posted.Add));

			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(dispatcher);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(file, matchCount: 1)));

		FoundObjectRowViewModel row = (FoundObjectRowViewModel)sut.Results.Rows[0];

		// Act
		sut.Receive(new FileContentsEditedMessage(file.Id));

		bool isMarkedAtOnce = row.IsChangedAfterSearch;

		foreach (Action action in posted)
		{
			action();
		}

		// Assert
		isMarkedAtOnce
			.Should()
			.BeFalse();

		row.IsChangedAfterSearch
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(NoteEditedMessage)" />: an object whose note was edited after the search is
	/// marked when the search looked into the notes, whatever the chips choose since.
	/// </summary>
	[Test]
	public async Task Receive_NoteEdited_Marks_The_Object_Of_A_Search_In_Notes([Values] bool searchNotes)
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		sut.SearchNotes = searchNotes;

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(folder, matchCount: 1)));

		sut.SearchNotes = !searchNotes;

		// Act
		sut.Receive(new NoteEditedMessage(folder.Id));

		// Assert
		sut.Results.Rows.OfType<FoundObjectRowViewModel>().Select(static x => x.IsChangedAfterSearch)
			.Should()
			.Equal(searchNotes);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(ObjectDeletedMessage)" />: the text selected in a deleted decrypted file
	/// leaves the search box; the text of a plain file and of a file that stays do not.
	/// </summary>
	[TestCase(EncryptionStatus.Decrypted, true, null)]
	[TestCase(EncryptionStatus.Decrypted, false, "selected")]
	[TestCase(EncryptionStatus.None, true, "selected")]
	public void Receive_ObjectDeleted_Takes_Out_The_Text_Of_A_Decrypted_File(
		EncryptionStatus status,
		bool isDeleted,
		string? expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: status);

		FileDto other = ItemDtoFactory.CreateFileDto(encryptionStatus: status);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			StrongReferenceMessenger messenger = new();

			messenger.Register<SelectedTextMessage>(this, (_, message) => message.Reply(new SelectedText("selected", file.Id)));

			WorkSession session = new();

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut
			.ShowCommand
			.Execute(null);

		// Act
		sut.Receive(new ObjectDeletedMessage(isDeleted ? file : other));

		// Assert
		sut.Text
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(ObjectDeletedMessage)" />: a deleted folder takes the rows of everything it
	/// held off the list.
	/// </summary>
	[Test]
	public async Task Receive_ObjectDeleted_Takes_The_Contents_Of_A_Folder_Off_The_List()
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		FileDto nested = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [ItemDtoFactory.CreateFolderDto(children: [nested])]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(nested, matchCount: 1)));

		// Act
		sut.Receive(new ObjectDeletedMessage(folder));

		// Assert
		sut.Results.Rows
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(ShowProgressBarMessage)" />: no hidden value is read while an action goes on.
	/// </summary>
	[Test]
	public async Task Receive_ShowProgressBar_Keeps_The_Hidden_Values_Unread([Values] bool isEnded)
	{
		// Arrange
		IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hiddenValueReader);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Act
		sut.Receive(new ShowProgressBarMessage(true));

		if (isEnded)
		{
			sut.Receive(new ShowProgressBarMessage(false));
		}

		await sut
			.RecordCommands
			.CopyValueCommand
			.ExecuteAsync(new ValueRowViewModel(
				ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset),
				SearchResultFactory.CreateRecordMatch(key: null, value: null),
				TextQueryFactory.CreateTextQuery()));

		// Assert
		await hiddenValueReader
			.Received(isEnded ? 1 : 0)
			.ReadAsync(Arg.Any<HiddenValueRequest>());
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(ShowProgressBarMessage)" />: an action that goes on stops the search and
	/// keeps a new one off until it ends; one that has ended by the time the UI thread hears of it does neither.
	/// </summary>
	[Test]
	public async Task Receive_ShowProgressBar_Stops_The_Search_While_The_Action_Goes_On([Values] bool isEndedAtOnce)
	{
		// Arrange
		List<Action> posted = [];

		IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

			dispatcher.Post(Arg.Do<Action>(posted.Add));

			builder.RegisterInstance(dispatcher);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Act
		sut.Receive(new ShowProgressBarMessage(true));

		if (isEndedAtOnce)
		{
			sut.Receive(new ShowProgressBarMessage(false));
		}

		foreach (Action action in posted)
		{
			action();
		}

		// Assert
		runner
			.Received(isEndedAtOnce ? 0 : 1)
			.Cancel();

		sut.IsSearching
			.Should()
			.Be(isEndedAtOnce);

		sut.SearchCommand.CanExecute(null)
			.Should()
			.Be(isEndedAtOnce);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: an empty search box starts no search, white space is a query as
	/// any other.
	/// </summary>
	[TestCase(null, false)]
	[TestCase("", false)]
	[TestCase(" ", true)]
	public void SearchCommand_Is_Off_Without_A_Text(string? text, bool expected)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Act
		sut.Text = text;

		// Assert
		sut.SearchCommand.CanExecute(null)
			.Should()
			.Be(expected);

		sut.SearchOrStopCommand.CanExecute(null)
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: the second search takes the results of the first one off the
	/// list as it starts, while an emptied search box leaves them.
	/// </summary>
	[Test]
	public async Task SearchCommand_Replaces_The_Results()
	{
		// Arrange
		Action<ContentSearchReport>? report = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Any<ContentSearchRequest>(), Arg.Do<Action<ContentSearchReport>>(x => report = x))
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		report!(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Act
		sut.Text = null;

		int rowsOfAnEmptyBox = sut.Results.Rows.Count;

		sut.Text = "other";

		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Assert
		rowsOfAnEmptyBox
			.Should()
			.Be(2);

		sut.Results.Rows
			.Should()
			.BeEmpty();

		sut.IsSearching
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: with checks only the checked objects are searched, a folder with
	/// everything inside it, and a folder checked in part is not; the white space of the query stays.
	/// </summary>
	[Test]
	public async Task SearchCommand_Searches_Only_The_Checked_Objects()
	{
		// Arrange
		ContentSearchRequest? request = null;

		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [first, second]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Do<ContentSearchRequest>(x => request = x), Arg.Any<Action<ContentSearchReport>>())
				.Returns(Task.CompletedTask);

			WorkSession session = new();

			session
				.Hierarchy
				.Add(ItemDtoFactory.CreateFolderDto(children: [ItemDtoFactory.CreateFileDto(), folder]));

			builder.RegisterInstance(runner);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();
		});

		mock
			.Create<ICheckMarks>()
			.Toggle(folder);

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = " needle ";

		// Act
		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Assert
		request!.Objects
			.Should()
			.Equal(folder, first, second);

		request.Query.Text
			.Should()
			.Be(" needle ");
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: without checks every object is searched in the order of the tree, a
	/// folder before what is inside it.
	/// </summary>
	[Test]
	public async Task SearchCommand_Searches_The_Objects_Of_The_Tree_In_Its_Order()
	{
		// Arrange
		ContentSearchRequest? request = null;

		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		FileDto last = ItemDtoFactory.CreateFileDto();

		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		FolderDto folder = ItemDtoFactory.CreateFolderDto(children: [first, dataset, second]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Do<ContentSearchRequest>(x => request = x), Arg.Any<Action<ContentSearchReport>>())
				.Returns(Task.CompletedTask);

			WorkSession session = new();

			session
				.Hierarchy
				.AddRange([folder, last]);

			builder.RegisterInstance(runner);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		// Act
		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Assert
		request!.Objects
			.Should()
			.Equal(folder, first, dataset, second, last);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: the chips choose what the search looks into.
	/// </summary>
	[TestCase(true, false, false, ContentSearchScopes.Files)]
	[TestCase(false, true, false, ContentSearchScopes.Datasets)]
	[TestCase(false, false, true, ContentSearchScopes.Notes)]
	[TestCase(true, true, true, ContentSearchScopes.Datasets | ContentSearchScopes.Files | ContentSearchScopes.Notes)]
	public async Task SearchCommand_Takes_The_Chosen_Scopes(
		bool searchFiles,
		bool searchDatasets,
		bool searchNotes,
		ContentSearchScopes expected)
	{
		// Arrange
		ContentSearchRequest? request = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Do<ContentSearchRequest>(x => request = x), Arg.Any<Action<ContentSearchReport>>())
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		sut.SearchDatasets = searchDatasets;

		sut.SearchFiles = searchFiles;

		sut.SearchNotes = searchNotes;

		// Act
		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Assert
		request!.Scopes
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: the query takes the text and the parameters of the panel.
	/// </summary>
	[TestCase(true, false)]
	[TestCase(false, true)]
	public async Task SearchCommand_Takes_The_Parameters(bool matchCase, bool wholeWord)
	{
		// Arrange
		ContentSearchRequest? request = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

			runner
				.RunAsync(Arg.Do<ContentSearchRequest>(x => request = x), Arg.Any<Action<ContentSearchReport>>())
				.Returns(Task.CompletedTask);

			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.MatchCase = matchCase;

		sut.Text = "needle";

		sut.WholeWord = wholeWord;

		// Act
		await sut
			.SearchCommand
			.ExecuteAsync(null);

		// Assert
		request!.Query
			.Should()
			.Be(new TextQuery
			{
				MatchCase = matchCase,
				Text = "needle",
				WholeWord = wholeWord
			});
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchOrStopCommand" />: the command stops the running search, also with an empty
	/// search box, and starts one otherwise.
	/// </summary>
	[Test]
	public async Task SearchOrStopCommand_Turns_The_Search_Around()
	{
		// Arrange
		IContentSearchRunner runner = Substitute.For<IContentSearchRunner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(runner);

			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "needle";

		// Act
		await sut
			.SearchOrStopCommand
			.ExecuteAsync(null);

		bool isStarted = sut.IsSearching;

		sut.Text = null;

		bool canStop = sut
			.SearchOrStopCommand
			.CanExecute(null);

		await sut
			.SearchOrStopCommand
			.ExecuteAsync(null);

		// Assert
		isStarted
			.Should()
			.BeTrue();

		canStop
			.Should()
			.BeTrue();

		sut.IsSearching
			.Should()
			.BeFalse();

		runner
			.Received(1)
			.Cancel();

		sut.Results.Totals!.State
			.Should()
			.Be(ContentSearchState.Cancelled);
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
				message.Reply(new SelectedText("selected", ObjectId: null));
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

		messenger.Register<SelectedTextMessage>(this, static (_, message) => message.Reply(new SelectedText("selected", ObjectId: null)));

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance<IMessenger>(messenger));

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.Text = "typed";

		// Act
		sut.ShowWithText(text is null ? null : new SelectedText(text, ObjectId: null));

		// Assert
		sut.Text
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Text" />: the text selected in a file leaves the search box once the contents of the
	/// file are hidden; an edited text stays, and so does one that came from another window.
	/// </summary>
	[TestCase(null, false, null)]
	[TestCase("edited", false, "edited")]
	[TestCase(null, true, "selected")]
	public void Text_Of_A_File_Goes_Once_Its_Contents_Are_Hidden(
		string? edited,
		bool isFromAnotherWindow,
		string? expected)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			StrongReferenceMessenger messenger = new();

			messenger.Register<SelectedTextMessage>(this, (_, message) => message.Reply(new SelectedText("selected", file.Id)));

			WorkSession session = new();

			session
				.Hierarchy
				.Add(file);

			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut
			.ShowCommand
			.Execute(null);

		if (edited is not null)
		{
			sut.Text = edited;
		}

		if (isFromAnotherWindow)
		{
			sut.ShowWithText(new SelectedText("selected", ObjectId: null));
		}

		// Act
		file.EncryptionStatus = EncryptionStatus.Encrypted;

		// Assert
		sut.Text
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Text" />: the text selected in the note of a folder leaves the search box once the
	/// contents of the folder are hidden.
	/// </summary>
	[Test]
	public void Text_Of_A_Note_Goes_Once_The_Contents_Of_Its_Folder_Are_Hidden()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Decrypted);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new();

			session
				.Hierarchy
				.Add(folder);

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		sut.ShowWithText(new SelectedText("selected", folder.Id));

		string? shown = sut.Text;

		// Act
		folder.EncryptionStatus = EncryptionStatus.Encrypted;

		// Assert
		shown
			.Should()
			.Be("selected");

		sut.Text
			.Should()
			.BeNull();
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

	/// <summary>
	/// <see cref="ContentSearchViewModel.ToggleDatasetsCommand" />, <see cref="ContentSearchViewModel.ToggleFilesCommand" />,
	/// <see cref="ContentSearchViewModel.ToggleNotesCommand" />: all scopes are on at first, each one turns on and off on its
	/// own, and the last one stays on.
	/// </summary>
	[Test]
	public void ToggleDatasetsCommand_ToggleFilesCommand_And_ToggleNotesCommand_Keep_One_Scope_On()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel sut = mock.Create<ContentSearchViewModel>();

		// Act
		sut
			.ToggleFilesCommand
			.Execute(null);

		sut
			.ToggleDatasetsCommand
			.Execute(null);

		sut
			.ToggleNotesCommand
			.Execute(null);

		bool areNotesKept = sut.SearchNotes;

		sut
			.ToggleDatasetsCommand
			.Execute(null);

		sut
			.ToggleNotesCommand
			.Execute(null);

		sut
			.ToggleDatasetsCommand
			.Execute(null);

		bool areDatasetsKept = sut.SearchDatasets;

		sut
			.ToggleFilesCommand
			.Execute(null);

		sut
			.ToggleDatasetsCommand
			.Execute(null);

		sut
			.ToggleFilesCommand
			.Execute(null);

		// Assert
		areNotesKept
			.Should()
			.BeTrue();

		areDatasetsKept
			.Should()
			.BeTrue();

		sut.SearchFiles
			.Should()
			.BeTrue();

		sut.SearchDatasets
			.Should()
			.BeFalse();

		sut.SearchNotes
			.Should()
			.BeFalse();
	}
	#endregion
}
