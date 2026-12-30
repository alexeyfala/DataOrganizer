using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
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
using NSubstitute;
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
	/// tip of the button tells which of the two it does.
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

		object? findTip = ToolTip.GetTip(sut.ContentSearchStart);

		// Act
		window.Click(sut.ContentSearchStart);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isStarted = viewModel.IsSearching;

		object? stopTip = ToolTip.GetTip(sut.ContentSearchStart);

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

		stopTip
			.Should()
			.NotBe(findTip);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.MatchCase" />, <see cref="ContentSearchViewModel.WholeWord" />: a click turns each
	/// parameter on, and none of them changes while a search runs.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Chips_Sets_The_Parameters_Between_Searches()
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

		// Act
		window.Click(sut.ContentSearchMatchCase);

		window.Click(sut.ContentSearchWholeWord);

		bool isMatchCaseOn = viewModel.MatchCase;

		bool isWholeWordOn = viewModel.WholeWord;

		window.Click(sut.ContentSearchStart);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Click(sut.ContentSearchMatchCase);

		window.Click(sut.ContentSearchWholeWord);

		// Assert
		isMatchCaseOn
			.Should()
			.BeTrue();

		isWholeWordOn
			.Should()
			.BeTrue();

		viewModel.MatchCase
			.Should()
			.BeTrue();

		viewModel.WholeWord
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.ClearResultsCommand" />: a click on the eraser empties the list and gives the focus to
	/// the search box with its text selected.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Eraser_Leads_To_The_Box()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		viewModel.Text = "needle";

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Click(sut.ContentSearchClear);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.Results.Rows
			.Should()
			.BeEmpty();

		sut.ContentSearchInput.IsFocused
			.Should()
			.BeTrue();

		sut.ContentSearchInput.SelectedText
			.Should()
			.Be("needle");
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.CollapseAllCommand" />: the object at the top of the list stays there, and the
	/// selected object stays selected.
	/// </summary>
	[AvaloniaTest]
	public void CollapseAllCommand_Holds_The_Object_At_The_Top()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results:
				[.. Enumerable.Range(0, 200).Select(static _ => SearchResultFactory.CreateObjectSearchResult(matchCount: 5))]));

		Dispatcher
			.UIThread
			.RunJobs();

		ContentSearchRowViewModelBase selected = viewModel.Results.Rows[600];

		sut
			.ContentSearchResults
			.ScrollIntoView(selected);

		sut.ContentSearchResults.SelectedItem = selected;

		Dispatcher
			.UIThread
			.RunJobs();

		ExplorerItemDtoBase topBefore = FindTopObject(sut.ContentSearchResults);

		// Act
		viewModel
			.Results
			.CollapseAllCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.Results.Rows
			.Should()
			.HaveCount(200);

		FindTopObject(sut.ContentSearchResults)
			.Should()
			.BeSameAs(topBefore);

		sut.ContentSearchResults.SelectedItem
			.Should()
			.BeSameAs(selected);
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: a double click beside the text of a match opens the match.
	/// </summary>
	[AvaloniaTest]
	public void Double_Click_On_A_Match_Opens_It()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(matchOpener));

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		TextQuery query = TextQueryFactory.CreateTextQuery();

		ObjectSearchResult result = SearchResultFactory.CreateObjectSearchResult(file, matchCount: 2);

		viewModel
			.Results
			.Begin(query);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: result));

		Dispatcher
			.UIThread
			.RunJobs();

		// The middle of the row lies right of its short text.
		Control row = sut.ContentSearchResults.ContainerFromIndex(2)!;

		// Act
		window.Click(row);

		window.Click(row);

		// Assert
		matchOpener.Received(1).Open(
			file,
			result.Matches[1],
			query);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.ToggleExpandedCommand" />: a double click on the row of an object and a single
	/// click on its arrow collapse it, while a double click on the arrow turns it twice.
	/// </summary>
	[AvaloniaTest]
	public void Double_Click_On_An_Object_And_A_Click_On_Its_Arrow_Collapse_It()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 1),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		Dispatcher
			.UIThread
			.RunJobs();

		FoundObjectRowViewModel first = (FoundObjectRowViewModel)viewModel.Results.Rows[0];

		FoundObjectRowViewModel second = (FoundObjectRowViewModel)viewModel.Results.Rows[2];

		Control firstRow = sut.ContentSearchResults.ContainerFromIndex(0)!;

		ToggleButton secondArrow = sut
			.ContentSearchResults
			.ContainerFromIndex(2)!
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.Single();

		// Act
		window.Click(secondArrow);

		window.Click(secondArrow);

		bool isExpandedAfterDoubleClick = second.IsExpanded;

		string? collapseName = ControlAutomationPeer
			.CreatePeerForElement(secondArrow)
			.GetName();

		window.Click(firstRow);

		window.Click(firstRow);

		window.Click(secondArrow);

		// Assert
		isExpandedAfterDoubleClick
			.Should()
			.BeTrue();

		first.IsExpanded
			.Should()
			.BeFalse();

		second.IsExpanded
			.Should()
			.BeFalse();

		collapseName
			.Should()
			.NotBeNullOrEmpty();

		ControlAutomationPeer.CreatePeerForElement(secondArrow).GetName()
			.Should()
			.NotBeNullOrEmpty()
			.And
			.NotBe(collapseName);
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
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: Enter opens the match selected in the results.
	/// </summary>
	[AvaloniaTest]
	public void Enter_In_The_Results_Opens_The_Selected_Match()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(matchOpener));

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		TextQuery query = TextQueryFactory.CreateTextQuery();

		ObjectSearchResult result = SearchResultFactory.CreateObjectSearchResult(file, matchCount: 2);

		viewModel
			.Results
			.Begin(query);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: result));

		Dispatcher
			.UIThread
			.RunJobs();

		window.Click(sut.ContentSearchResults.ContainerFromIndex(1)!);

		window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);

		// Act
		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		// Assert
		matchOpener.Received(1).Open(
			file,
			result.Matches[1],
			query);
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
			.Begin(TextQueryFactory.CreateTextQuery());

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
	/// <see cref="ContentSearchViewModel.ToggleMatchCaseCommand" />,
	/// <see cref="ContentSearchViewModel.ToggleWholeWordCommand" />: the keys in the panel turn their own parameter on and
	/// off, and its chip follows.
	/// </summary>
	[TestCase(PhysicalKey.C, true)]
	[TestCase(PhysicalKey.W, false)]
	[AvaloniaTest]
	public void Keys_In_The_Panel_Turn_Their_Parameter_On_And_Off(PhysicalKey key, bool isMatchCaseKey)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		RawInputModifiers modifiers = OperatingSystem.IsMacOS()
			? RawInputModifiers.Alt | RawInputModifiers.Meta
			: RawInputModifiers.Alt;

		sut
			.ContentSearchInput
			.Focus();

		// Act
		window.KeyPressQwerty(key, modifiers);

		bool? isMatchCaseChecked = sut
			.ContentSearchMatchCase
			.IsChecked;

		bool? isWholeWordChecked = sut
			.ContentSearchWholeWord
			.IsChecked;

		window.KeyPressQwerty(key, modifiers);

		// Assert
		isMatchCaseChecked
			.Should()
			.Be(isMatchCaseKey);

		isWholeWordChecked
			.Should()
			.Be(!isMatchCaseKey);

		viewModel.MatchCase
			.Should()
			.BeFalse();

		viewModel.WholeWord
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
	/// <c>FoundObjectRowTemplate</c>: the row of an object tells that its contents are decrypted and that they were edited
	/// after the search, each by an element of its own with a name for UI Automation.
	/// </summary>
	[AvaloniaTest]
	public void Rows_Show_The_Marks_Of_An_Object()
	{
		// Arrange
		FileDto edited = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 1),
				SearchResultFactory.CreateObjectSearchResult(ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted), matchCount: 1),
				SearchResultFactory.CreateObjectSearchResult(edited, matchCount: 1)));

		// Act
		viewModel
			.Results
			.MarkChanged(edited.Id);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		int plainCount = CountNames(sut.ContentSearchResults.ContainerFromIndex(0)!);

		CountNames(sut.ContentSearchResults.ContainerFromIndex(2)!)
			.Should()
			.Be(plainCount + 1);

		CountNames(sut.ContentSearchResults.ContainerFromIndex(4)!)
			.Should()
			.Be(plainCount + 1);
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
			.Begin(TextQueryFactory.CreateTextQuery());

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
			.Begin(TextQueryFactory.CreateTextQuery());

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
			.Begin(TextQueryFactory.CreateTextQuery());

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

	#region Helpers
	/// <summary>
	/// Counts the shown elements of a row that UI Automation knows by a name.
	/// </summary>
	private static int CountNames(Control row)
	{
		return row
			.GetVisualDescendants()
			.OfType<Control>()
			.Where(static x => x.IsEffectivelyVisible)
			.Select(static x => ControlAutomationPeer.CreatePeerForElement(x))
			.Count(static x => x.IsControlElement() && !string.IsNullOrEmpty(x.GetName()));
	}

	/// <summary>
	/// Returns the object of the row at the top of the list.
	/// </summary>
	private static ExplorerItemDtoBase FindTopObject(ListBox list)
	{
		Control top = list
			.GetRealizedContainers()
			.Where(x => x.TranslatePoint(new Point(0.0, x.Bounds.Height), list)!.Value.Y > 0.5)
			.MinBy(x => x.TranslatePoint(default, list)!.Value.Y)!;

		return ((ContentSearchRowViewModelBase)list.ItemFromContainer(top)!).Item;
	}
	#endregion
}
