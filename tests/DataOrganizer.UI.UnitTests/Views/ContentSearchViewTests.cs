using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Services;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.Notifications.Messages;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.ViewModels.ContentSearch;
using DataOrganizer.UI.Views;
using DataOrganizer.Workflows.AppLifecycle.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="ContentSearchView" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchOrStopCommand" />: a click on the button of a running search stops it, and the
	/// caption of the button tells which of the two it does.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Button_Starts_And_Stops_The_Search()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		viewModel.Text = "needle";

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		object? findCaption = sut
			.ContentSearchStart
			.Content;

		// Act
		window.Click(sut.ContentSearchStart);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isStarted = viewModel.IsSearching;

		object? stopCaption = sut
			.ContentSearchStart
			.Content;

		window.Click(sut.ContentSearchStart);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		isStarted
			.Should()
			.BeTrue();

		viewModel.IsSearching
			.Should()
			.BeFalse();

		stopCaption
			.Should()
			.NotBe(findCaption);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.SearchCommand" />: Enter in the search box starts the search.
	/// </summary>
	[AvaloniaTest]
	public void Enter_In_The_Box_Starts_The_Search()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<CheckMarks>()
				.As<ICheckMarks>();

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		viewModel.Text = "needle";

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		sut
			.ContentSearchInput
			.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		// Assert
		viewModel.IsSearching
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.HideCommand" />: Escape hides the panel from the list of the results too.
	/// </summary>
	[AvaloniaTest]
	public void Escape_In_The_Results_Hides_The_Panel()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		viewModel.ShowWithText("needle");

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(1);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.ContentSearchResults
			.ContainerFromIndex(1)!
			.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		// Assert
		viewModel.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.Receive(ShowProgressBarMessage)" />: an action that reports from a worker thread
	/// turns the search button off on the UI thread, and on again once it ends.
	/// </summary>
	[AvaloniaTest]
	public async Task Receive_ShowProgressBar_From_A_Worker_Thread_Turns_The_Button_Off()
	{
		// Arrange
		StrongReferenceMessenger messenger = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		viewModel.Text = "needle";

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		// Act
		await Task.Run(() => messenger.Send(new ShowProgressBarMessage(true)));

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOnDuringTheAction = sut
			.ContentSearchStart
			.IsEffectivelyEnabled;

		await Task.Run(() => messenger.Send(new ShowProgressBarMessage(false)));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		isOnDuringTheAction
			.Should()
			.BeFalse();

		sut.ContentSearchStart.IsEffectivelyEnabled
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Rows" />: the row of a match shows its line with the match highlighted, and
	/// UI Automation knows each row by its text, a renamed file by its new name.
	/// </summary>
	[AvaloniaTest]
	public void Rows_Show_The_Matches_Highlighted_And_Named()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(1);

		// Act
		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: new ObjectSearchResult
			{
				Item = file,
				Matches = [SearchResultFactory.CreateTextMatch(lineNumber: 7, lead: "a ")],
				Status = ObjectSearchStatus.Searched
			}));

		file.Name = "renamed";

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		Control fileRow = sut.ContentSearchResults.ContainerFromIndex(0)!;

		Control matchRow = sut.ContentSearchResults.ContainerFromIndex(1)!;

		Run[] runs = [.. matchRow
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.SelectMany(static x => x.Inlines ?? [])
			.OfType<Run>()];

		runs.Where(static x => x.Background == TextHighlight.Brush).Select(static x => x.Text)
			.Should()
			.Equal("needle");

		ControlAutomationPeer.CreatePeerForElement(matchRow).GetName()
			.Should()
			.Be("a needle 7");

		ControlAutomationPeer.CreatePeerForElement(fileRow).GetName()
			.Should()
			.Be("renamed");
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: a scrolled list shows the rows it comes to in the views built for the rows it has
	/// left, each with the text of its new row.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Of_The_Results_Rebinds_The_Views()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(1);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 500)));

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.ContentSearchResults
			.ScrollIntoView(500);

		Dispatcher
			.UIThread
			.RunJobs();

		TextBlock[] texts = [.. sut
			.ContentSearchResults
			.GetVisualDescendants()
			.OfType<TextBlock>()];

		// Act
		sut
			.ContentSearchResults
			.ScrollIntoView(250);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextBlock[] shownTexts = [.. sut
			.ContentSearchResults
			.ContainerFromIndex(250)!
			.GetVisualDescendants()
			.OfType<TextBlock>()];

		texts
			.Should()
			.Contain(shownTexts);

		shownTexts.Select(static x => x.Inlines is { Count: > 0 } inlines ? inlines.Text : x.Text)
			.Should()
			.Equal("250", "needle 250");
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Rows" />: the selected row stays selected as more results come and as an
	/// object above it leaves.
	/// </summary>
	[AvaloniaTest]
	public void Selection_Stays_With_Its_Row_As_The_Results_Change()
	{
		// Arrange
		FileDto deleted = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<InlineDispatcherAccessor>()
			.As<IDispatcherAccessor>());

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(3);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Running,
				SearchResultFactory.CreateObjectSearchResult(deleted, matchCount: 2),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 2)));

		ContentSearchRowViewModelBase selected = viewModel.Results.Rows[4];

		sut.ContentSearchResults.SelectedItem = selected;

		// Act
		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 2)));

		object? selectedAfterMoreResults = sut
			.ContentSearchResults
			.SelectedItem;

		viewModel
			.Results
			.RemoveDeleted(new HashSet<Guid> { deleted.Id });

		// Assert
		selectedAfterMoreResults
			.Should()
			.BeSameAs(selected);

		sut.ContentSearchResults.SelectedItem
			.Should()
			.BeSameAs(selected);
	}
	#endregion
}
