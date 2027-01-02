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
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.DatasetRecords.Messages;
using DataOrganizer.Documents.Editor.Dto;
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
using DataOrganizer.Security.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Attributes;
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
	/// <see cref="ContentSearchViewModel.SearchDatasets" />, <see cref="ContentSearchViewModel.SearchFiles" />,
	/// <see cref="ContentSearchViewModel.SearchNotes" />: all scopes are on at first, a click turns each on and off, the chip of
	/// the last one stays on, and none of them changes while a search runs.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Chips_Chooses_The_Scopes_Between_Searches()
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
		window.Click(sut.ContentSearchFiles);

		window.Click(sut.ContentSearchDatasets);

		window.Click(sut.ContentSearchNotes);

		bool? isLastNotesChipOn = sut
			.ContentSearchNotes
			.IsChecked;

		window.Click(sut.ContentSearchDatasets);

		window.Click(sut.ContentSearchStart);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Click(sut.ContentSearchFiles);

		window.Click(sut.ContentSearchNotes);

		// Assert
		isLastNotesChipOn
			.Should()
			.BeTrue();

		sut.ContentSearchFiles.IsChecked
			.Should()
			.BeFalse();

		sut.ContentSearchDatasets.IsChecked
			.Should()
			.BeTrue();

		sut.ContentSearchNotes.IsChecked
			.Should()
			.BeTrue();

		viewModel.SearchFiles
			.Should()
			.BeFalse();

		viewModel.SearchDatasets
			.Should()
			.BeTrue();

		viewModel.SearchNotes
			.Should()
			.BeTrue();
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
	/// <see cref="ContentSearchView" />: a click on a button inside the row of a group or a record selects the row, as Enter
	/// opens the selected one.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Copy_Button_Selects_Its_Row([Values(1, 2, 3)] int index)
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
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				SearchResultFactory.CreateGroupMatch(),
				SearchResultFactory.CreateRecordMatch(group: SearchResultFactory.CreateFoundGroup()),
				SearchResultFactory.CreateRecordMatch(key: null, group: SearchResultFactory.CreateFoundGroup())
			])));

		sut.ContentSearchResults.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		Button copyButton = sut
			.ContentSearchResults
			.ContainerFromIndex(index)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.Last()
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(static x => x.IsEffectivelyVisible);

		// Act
		window.Click(copyButton);

		// Assert
		sut.ContentSearchResults.SelectedIndex
			.Should()
			.Be(index);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyValueCommand" />: the copy button of a hidden value copies and pulses the
	/// value alone, in a record with a key and without one.
	/// </summary>
	[AvaloniaTest]
	public async Task Click_On_The_Copy_Button_Takes_A_Hidden_Value([Values] bool hasKey)
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(true);

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("needle");

			builder.RegisterInstance(clipboardWriter);

			builder.RegisterInstance(hiddenValueReader);
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				matches: [SearchResultFactory.CreateRecordMatch(hasKey ? "key" : null, value: null)])));

		Dispatcher
			.UIThread
			.RunJobs();

		DatasetFieldView[] fields = [.. sut
			.ContentSearchResults
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()];

		// Act
		window.Click(fields[^1]
			.GetVisualDescendants()
			.OfType<Button>()
			.First(static x => x.IsEffectivelyVisible));

		Dispatcher
			.UIThread
			.RunJobs();

		// The pulse puts a brush of its own under the field before it plays.
		bool[] pulses = [.. fields.Select(static x => x.AreaBrush is not null)];

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("needle", isSensitive: false);

		pulses
			.Should()
			.Equal(hasKey ? [false, true] : [true]);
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
	/// <see cref="RecordMatchCommandsViewModel.ToggleValueCommand" />: the eye of a hidden value shows it in its row and hides
	/// it again, in a record with a key and without one; a value found open has no eye.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Eye_Shows_And_Hides_The_Value([Values] bool hasKey)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("a needle");

			builder.RegisterInstance(hiddenValueReader);
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel.ShowWithText(null);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				SearchResultFactory.CreateRecordMatch(hasKey ? "key" : null, value: null),
				SearchResultFactory.CreateRecordMatch(hasKey ? "key" : null)
			])));

		Dispatcher
			.UIThread
			.RunJobs();

		ToggleButton eye = sut
			.ContentSearchResults
			.GetVisualDescendants()
			.OfType<BoundToggleButton>()
			.Single(static x => x.IsEffectivelyVisible);

		string[] before = [.. ReadTexts(sut.ContentSearchResults)];

		// Act
		window.Click(eye);

		Dispatcher
			.UIThread
			.RunJobs();

		string[] opened = [.. ReadTexts(sut.ContentSearchResults)];

		bool? isClosedWhileShown = eye.IsChecked;

		window.Click(eye);

		Dispatcher
			.UIThread
			.RunJobs();

		string[] after = [.. ReadTexts(sut.ContentSearchResults)];

		// Assert
		before
			.Should()
			.NotContain(static x => x.Contains("a needle"));

		opened
			.Should()
			.Contain(static x => x.Contains("a needle"));

		isClosedWhileShown
			.Should()
			.BeFalse();

		after
			.Should()
			.Equal(before);
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: a click on the row of an object held at the top over its matches selects it and leads
	/// to its own place, also when it has the focus already.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Held_Row_Of_An_Object_Leads_To_Its_Place([Values] bool isFocused)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut, height: 300.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 5),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100)));

		Dispatcher
			.UIThread
			.RunJobs();

		ListBox list = sut.ContentSearchResults;

		ContentSearchRowViewModelBase row = viewModel.Results.Rows[6];

		if (isFocused)
		{
			window.Click(list.ContainerFromItem(row)!);
		}

		list.Scroll!.Offset = new Vector(0.0, 1000.0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Click(list.ContainerFromItem(row)!);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		list.SelectedItem
			.Should()
			.BeSameAs(row);

		FindTop(list, row)
			.Should()
			.Be(0.0);

		FindTop(list, viewModel.Results.Rows[7])
			.Should()
			.Be(list.ContainerFromItem(row)!.Bounds.Height);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.OpenLinkCommand" />: a click on the mask of a hidden link opens the link, in
	/// a record with a key and without one.
	/// </summary>
	[AvaloniaTest]
	public void Click_On_The_Mask_Of_A_Link_Opens_It([Values] bool hasKey)
	{
		// Arrange
		IProcessLauncher processLauncher = Substitute.For<IProcessLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("https://example.com/needle");

			builder.RegisterInstance(hiddenValueReader);

			builder.RegisterInstance(processLauncher);
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				matches: [SearchResultFactory.CreateRecordMatch(hasKey ? "key" : null, value: null, isLink: true)])));

		Dispatcher
			.UIThread
			.RunJobs();

		HyperlinkButton link = sut
			.ContentSearchResults
			.GetVisualDescendants()
			.OfType<HyperlinkButton>()
			.Single(static x => x.IsEffectivelyVisible);

		// Act (the mask is short, and the empty place after it takes no click).
		window.Click(link.TranslatePoint(new Point(4.0, link.Bounds.Height / 2.0), window)!.Value);

		// Assert
		processLauncher
			.Received(1)
			.OpenWithShell("https://example.com/needle");
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.ToggleExpandedCommand" />: a click on the arrow of the row held at the top over
	/// its matches, or a double click on the row, collapses the object and leaves its row at the top.
	/// </summary>
	[AvaloniaTest]
	public void Clicks_On_The_Held_Row_Of_An_Object_Collapse_It([Values] bool onArrow)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut, height: 300.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 5),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100)));

		Dispatcher
			.UIThread
			.RunJobs();

		ListBox list = sut.ContentSearchResults;

		ContentSearchRowViewModelBase row = viewModel.Results.Rows[6];

		list.Scroll!.Offset = new Vector(0.0, 1000.0);

		Dispatcher
			.UIThread
			.RunJobs();

		Control container = list.ContainerFromItem(row)!;

		ToggleButton arrow = container
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.Single();

		// Act
		if (onArrow)
		{
			window.Click(arrow);
		}
		else
		{
			window.Click(container);

			window.Click(container);
		}

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.Results.Rows
			.Should()
			.HaveCount(108);

		FindTop(list, row)
			.Should()
			.Be(0.0);

		FindTop(list, viewModel.Results.Rows[7])
			.Should()
			.Be(container.Bounds.Height);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.CollapseAllCommand" />: the object at the top of the list stays there, also when
	/// its matches fill the whole list, and the selected object stays selected.
	/// </summary>
	[AvaloniaTest]
	public void CollapseAllCommand_Holds_The_Object_At_The_Top([Values(5, 100)] int matchCount)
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
				[.. Enumerable.Range(0, 200).Select(_ => SearchResultFactory.CreateObjectSearchResult(matchCount: matchCount))]));

		Dispatcher
			.UIThread
			.RunJobs();

		// The row of an object in the middle of the list.
		ContentSearchRowViewModelBase selected = viewModel.Results.Rows[100 * (matchCount + 1)];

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
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: a double click on a button inside a row, of the copy or of the
	/// eye, works the button alone.
	/// </summary>
	[AvaloniaTest]
	public void Double_Click_On_A_Button_Of_A_Row_Opens_Nothing([Values] bool onEye)
	{
		// Arrange
		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(matchOpener));

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				matches: [SearchResultFactory.CreateRecordMatch(key: null, value: null)])));

		Dispatcher
			.UIThread
			.RunJobs();

		Button button = sut
			.ContentSearchResults
			.ContainerFromIndex(1)!
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(x => x.IsEffectivelyVisible && (x is ToggleButton) == onEye);

		// Act
		window.Click(button);

		window.Click(button);

		// Assert
		matchOpener
			.DidNotReceiveWithAnyArgs()
			.Open(default!, default!);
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

		ObjectSearchResult result = SearchResultFactory.CreateObjectSearchResult(
			file,
			matches: [SearchResultFactory.CreateTextMatch(), SearchResultFactory.CreateTextMatch(offset: 10)]);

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
		matchOpener
			.Received(1)
			.Open(file, EditorTargetFactory.CreateTextTarget(query, offset: 10));
	}

	/// <summary>
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: a double click on the row of a group, of a record with a key or
	/// without one, or of a match in a note opens the dataset at its place.
	/// </summary>
	[AvaloniaTest]
	public void Double_Click_On_A_Row_Of_A_Dataset_Opens_It([Values(1, 2, 3, 4)] int index)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(matchOpener);

			// The rows of a dataset ask its editor what it shows.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		TextQuery query = TextQueryFactory.CreateTextQuery();

		viewModel
			.Results
			.Begin(query);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				dataset,
				matches:
				[
					SearchResultFactory.CreateGroupMatch(SearchResultFactory.CreateFoundGroup(position: 1)),
					SearchResultFactory.CreateRecordMatch(position: 2),
					SearchResultFactory.CreateRecordMatch(
						key: null,
						noteMatch: SearchResultFactory.CreateTextMatch(),
						position: 3)
				])));

		Dispatcher
			.UIThread
			.RunJobs();

		Control row = sut.ContentSearchResults.ContainerFromIndex(index)!;

		RecordTarget[] targets =
		[
			EditorTargetFactory.CreateRecordTarget("group", position: 1, query, isGroup: true),
			EditorTargetFactory.CreateRecordTarget("key", position: 2, query),
			EditorTargetFactory.CreateRecordTarget(name: null, position: 3, query),
			EditorTargetFactory.CreateRecordTarget(name: null, position: 3, query, noteOffset: 0)
		];

		// Act
		window.Click(row);

		window.Click(row);

		// Assert
		matchOpener.ReceivedCalls()
			.Should()
			.ContainSingle();

		matchOpener
			.Received(1)
			.Open(dataset, targets[index - 1]);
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
	/// <see cref="ContentSearchViewModel.OpenMatchCommand" />: the row of a match in the note of a folder shows it highlighted
	/// after the word for a note, right below the folder, and a double click opens the note.
	/// </summary>
	[AvaloniaTest]
	public void Double_Click_On_The_Note_Of_A_Folder_Opens_It()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IMatchOpener matchOpener = Substitute.For<IMatchOpener>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(matchOpener));

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		TextQuery query = TextQueryFactory.CreateTextQuery();

		viewModel
			.Results
			.Begin(query);

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				folder,
				matches: [new ObjectNoteMatch(SearchResultFactory.CreateTextMatch(offset: 10))])));

		Dispatcher
			.UIThread
			.RunJobs();

		Control row = sut.ContentSearchResults.ContainerFromIndex(1)!;

		string?[] highlighted =
		[
			.. row
				.GetVisualDescendants()
				.OfType<TextBlock>()
				.SelectMany(static x => x.Inlines ?? [])
				.OfType<Run>()
				.Where(static x => x.Background == TextHighlight.Brush)
				.Select(static x => x.Text)
		];

		// Act
		window.Click(row);

		window.Click(row);

		// Assert
		highlighted
			.Should()
			.Equal("needle");

		matchOpener.Received(1).OpenNote(
			folder,
			query,
			10);
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: each field of a group and of a record is dragged with its own text, a hidden value with
	/// the one read for the drag, and pulses once the text is taken.
	/// </summary>
	[TestCase(1, 0, "group")]
	[TestCase(2, 0, "key")]
	[TestCase(2, 1, "needle")]
	[TestCase(3, 0, "value")]
	[TestCase(4, 0, "secret")]
	[TestCase(4, 1, "hidden")]
	[TestCase(5, 0, "hidden")]
	[AvaloniaTest]
	public void Drag_Of_A_Field_Carries_Its_Text(
		int rowIndex,
		int fieldIndex,
		string expected)
	{
		// Arrange
		string? droppedText = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			IStoredHiddenValue hiddenValue = Substitute.For<IStoredHiddenValue>();

			hiddenValue
				.Open()
				.Returns("hidden");

			hiddenValueReader
				.PrepareAsync(Arg.Any<HiddenValueRequest>())
				.Returns(hiddenValue);

			builder.RegisterInstance(hiddenValueReader);
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Border target = new()
		{
			Background = Brushes.Transparent
		};

		DragDrop.SetAllowDrop(target, true);

		target.AddHandler(DragDrop.DropEvent, (_, e) => droppedText = e
			.DataTransfer
			.TryGetText());

		Grid.SetRow(target, 1);

		Window window = HeadlessWindow.Show(new Grid
		{
			Children =
			{
				sut,
				target
			},
			RowDefinitions = RowDefinitions.Parse("*,40")
		});

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				SearchResultFactory.CreateGroupMatch(),
				SearchResultFactory.CreateRecordMatch(group: SearchResultFactory.CreateFoundGroup()),
				SearchResultFactory.CreateRecordMatch(key: null, "value", SearchResultFactory.CreateFoundGroup()),
				SearchResultFactory.CreateRecordMatch("secret", value: null, SearchResultFactory.CreateFoundGroup()),
				SearchResultFactory.CreateRecordMatch(key: null, value: null, SearchResultFactory.CreateFoundGroup())
			])));

		Dispatcher
			.UIThread
			.RunJobs();

		DatasetFieldView field = sut
			.ContentSearchResults
			.ContainerFromIndex(rowIndex)!
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.ElementAt(fieldIndex);

		NamedTextBlock text = field
			.GetVisualDescendants()
			.OfType<NamedTextBlock>()
			.First(static x => x.IsEffectivelyVisible);

		// Act
		window.DragAndDrop(window.CenterOf(text), window.CenterOf(target));

		// The pulse puts a brush of its own under the field before it plays.
		bool isPulsed = field.AreaBrush is not null;

		// Assert
		droppedText
			.Should()
			.Be(expected);

		isPulsed
			.Should()
			.BeTrue();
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

		ObjectSearchResult result = SearchResultFactory.CreateObjectSearchResult(
			file,
			matches: [SearchResultFactory.CreateTextMatch(), SearchResultFactory.CreateTextMatch(offset: 10)]);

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
		matchOpener
			.Received(1)
			.Open(file, EditorTargetFactory.CreateTextTarget(query, offset: 10));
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

		viewModel.ShowWithText(new SelectedText("needle", ObjectId: null));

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
	/// <c>KeyValueRowContextMenuTemplate</c>: the open menu of a record closes as the contents of its dataset are hidden.
	/// </summary>
	[AvaloniaTest]
	public void Menu_Of_A_Record_Closes_As_Its_Row_Leaves()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted, kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(static builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				dataset,
				matches: [SearchResultFactory.CreateRecordMatch()])));

		Dispatcher
			.UIThread
			.RunJobs();

		Control row = sut.ContentSearchResults.ContainerFromIndex(1)!;

		FlyoutBase menu = FindRowGrid(row).ContextFlyout!;

		window.Click(window.CenterOf(row), MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		bool wasOpen = menu.IsOpen;

		// Act
		dataset.EncryptionStatus = EncryptionStatus.Encrypted;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		menu.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <c>KeyValueRowContextMenuTemplate</c>: a click on the item of the menu copies the record, with a hidden value too, and
	/// pulses its key and its value.
	/// </summary>
	[AvaloniaTest]
	public async Task Menu_Of_A_Record_Copies_Its_Key_And_Value([Values] bool isHidden)
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(true);

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("needle");

			builder.RegisterInstance(clipboardWriter);

			builder.RegisterInstance(hiddenValueReader);
		});

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				SearchResultFactory.CreateRecordMatch(value: isHidden ? null : "needle"),
				SearchResultFactory.CreateRecordMatch("other")
			])));

		Dispatcher
			.UIThread
			.RunJobs();

		window.Click(window.CenterOf(sut.ContentSearchResults.ContainerFromIndex(1)!), MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		FlyoutButton item = window
			.GetVisualDescendants()
			.OfType<FlyoutButton>()
			.Single();

		// Act
		window.Click(item);

		Dispatcher
			.UIThread
			.RunJobs();

		// The pulse puts a brush of its own under the field before it plays.
		bool[] pulses = [.. sut
			.ContentSearchResults
			.GetVisualDescendants()
			.OfType<DatasetFieldView>()
			.Select(static x => x.AreaBrush is not null)];

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("key    needle", isSensitive: false);

		pulses
			.Should()
			.Equal(true, true, false, false);
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: an input inside the open note of a found record opens no menu of the record, leaves its
	/// row unselected and starts no drag, while the menu of the note text opens where it belongs.
	/// </summary>
	[AvaloniaTest]
	[TestCaseSource(typeof(NoteInputCases), nameof(NoteInputCases.All))]
	[NoteHost(typeof(ContentSearchView))]
	public void NoteInput_Leaves_A_Found_Record_Alone(NoteInput input, int textMenuOpenings)
	{
		// Arrange
		List<DatasetRecordDragEndedMessage> drags = [];

		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				SearchResultFactory.CreateRecordMatch(note: "Note")
			])));

		Dispatcher
			.UIThread
			.RunJobs();

		NoteView note = window
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		note.OpenNote();

		WeakReferenceMessenger
			.Default
			.Register<List<DatasetRecordDragEndedMessage>, DatasetRecordDragEndedMessage>(
				drags,
				static (recipient, message) => recipient.Add(message));

		// Act
		int openings = note.Give(input);

		bool isRecordMenuOpen = FindRowGrid(sut.ContentSearchResults.ContainerFromIndex(1)!)
			.ContextFlyout!
			.IsOpen;

		bool isTextMenuOpen = note
			.GetNoteText()
			.ContextFlyout!
			.IsOpen;

		// Assert
		isRecordMenuOpen
			.Should()
			.BeFalse();

		isTextMenuOpen
			.Should()
			.Be(textMenuOpenings > 0);

		openings
			.Should()
			.Be(textMenuOpenings);

		sut.ContentSearchResults.SelectedItem
			.Should()
			.BeNull();

		drags
			.Should()
			.BeEmpty();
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
	/// <see cref="ContentSearchResultsViewModel.RemoveDeleted" />: the row held at the top goes with its object, and the next
	/// object takes its place.
	/// </summary>
	[AvaloniaTest]
	public void RemoveDeleted_Gives_The_Place_Of_The_Held_Row_To_The_Next_Object()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<InlineDispatcherAccessor>()
			.As<IDispatcherAccessor>());

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut, height: 300.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 5),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100)));

		Dispatcher
			.UIThread
			.RunJobs();

		ListBox list = sut.ContentSearchResults;

		ContentSearchRowViewModelBase row = viewModel.Results.Rows[6];

		ContentSearchRowViewModelBase next = viewModel.Results.Rows[107];

		// The last matches of the object and the row of the next one are in view.
		list.ScrollIntoView(110);

		Dispatcher
			.UIThread
			.RunJobs();

		Control held = list.ContainerFromItem(row)!;

		// Act
		viewModel
			.Results
			.RemoveDeleted(new HashSet<Guid> { row.Item.Id });

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		held.IsAttachedToVisualTree()
			.Should()
			.BeFalse();

		FindTop(list, next)
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.HideValues" />: a value hidden in the editor leaves the elements of its row, what
	/// they show, their tips and their names for UI Automation.
	/// </summary>
	[AvaloniaTest]
	public void Rows_Give_Out_No_Value_Hidden_Later([Values] bool hasKey)
	{
		// Arrange
		const string secret = "https://example.com/needle";

		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<StrongReferenceMessenger>()
			.As<IMessenger>());

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		// Narrow, so that the value is cut and has a tip.
		HeadlessWindow.Show(sut, width: 260.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				dataset,
				matches: [SearchResultFactory.CreateRecordMatch(hasKey ? "key" : null, secret)])));

		Dispatcher
			.UIThread
			.RunJobs();

		string[] shownBefore = [.. ReadTexts(sut.ContentSearchResults)];

		// Act
		viewModel
			.Results
			.HideValues(dataset.Id, []);

		Dispatcher
			.UIThread
			.RunJobs();

		string[] shownAfter = [.. ReadTexts(sut.ContentSearchResults)];

		// Assert
		shownBefore
			.Should()
			.Contain(static x => x.Contains(secret));

		shownAfter
			.Should()
			.NotContain(static x => x.Contains(secret));
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: the notes of the records and the groups found get the identifier of their dataset.
	/// </summary>
	[AvaloniaTest]
	public void Rows_Give_The_Identifier_Of_The_Dataset_To_Its_Notes()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<StrongReferenceMessenger>()
			.As<IMessenger>());

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
				dataset,
				matches:
				[
					SearchResultFactory.CreateRecordMatch(note: "note"),
					SearchResultFactory.CreateRecordMatch(key: null, note: "note", position: 1),
					SearchResultFactory.CreateGroupMatch(SearchResultFactory.CreateFoundGroup(position: 2, note: "note"))
				])));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetVisualDescendants().OfType<NoteView>().Select(static x => x.ObjectId)
			.Should()
			.Equal(dataset.Id, dataset.Id, dataset.Id);
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: the texts of a dataset that match are highlighted, a hidden value by its whole mask and
	/// only when it matches, and the path of a group that heads its records is not.
	/// </summary>
	[AvaloniaTest]
	public void Rows_Highlight_The_Matches_Of_A_Dataset()
	{
		// Arrange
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
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				SearchResultFactory.CreateGroupMatch(SearchResultFactory.CreateFoundGroup("NEEDLE", position: 0)),
				SearchResultFactory.CreateRecordMatch("Needle", "other", SearchResultFactory.CreateFoundGroup("needle", position: 1)),
				SearchResultFactory.CreateRecordMatch("key", value: null, isValueMatch: true),
				SearchResultFactory.CreateRecordMatch("needle", value: null, isValueMatch: false),
				SearchResultFactory.CreateRecordMatch(key: null, "https://example.com/needle")
			])));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut
			.ContentSearchResults
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Where(static x => x.IsEffectivelyVisible)
			.SelectMany(static x => x.Inlines ?? [])
			.OfType<Run>()
			.Where(static x => x.Background == TextHighlight.Brush)
			.Select(static x => x.Text)
			.Should()
			.Equal("NEEDLE", "Needle", SecretMask.Text, "needle", "needle");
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
	/// <see cref="NoteView.NoteOwner" />: the open note of a found record closes once the scrolled list takes the view of its
	/// row for another record.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Of_The_Results_Closes_An_Open_Note()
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
			.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
			[
				.. Enumerable.Range(0, 500).Select(static x => SearchResultFactory.CreateRecordMatch(note: "Note", position: x))
			])));

		Dispatcher
			.UIThread
			.RunJobs();

		NoteView note = sut
			.ContentSearchResults
			.ContainerFromIndex(1)!
			.GetVisualDescendants()
			.OfType<NoteView>()
			.Single();

		object? owner = note.NoteOwner;

		note.OpenNote();

		bool wasOpen = note.IsNoteOpen;

		// Act
		// The first jump builds the rows it comes to before it frees the old ones, the second takes the freed ones.
		sut
			.ContentSearchResults
			.ScrollIntoView(250);

		Dispatcher
			.UIThread
			.RunJobs();

		sut
			.ContentSearchResults
			.ScrollIntoView(500);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		note.NoteOwner
			.Should()
			.NotBeNull()
			.And
			.NotBeSameAs(owner);

		note.IsNoteOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: while the matches of an object are scrolled through, its row lies over them at the top
	/// of the list and takes the pointer there.
	/// </summary>
	[AvaloniaTest]
	public void Scroll_Of_The_Results_Keeps_The_Row_Of_The_Object_Over_Its_Matches()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut, height: 300.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 5),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100)));

		Dispatcher
			.UIThread
			.RunJobs();

		ListBox list = sut.ContentSearchResults;

		ContentSearchRowViewModelBase row = viewModel.Results.Rows[6];

		// Act
		list.Scroll!.Offset = new Vector(0.0, 1000.0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		window.MouseMove(((Visual)list.Scroll).TranslatePoint(new Point(100.0, 10.0), window)!.Value);

		list.ContainerFromItem(row)!.IsPointerOver
			.Should()
			.BeTrue();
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

	/// <summary>
	/// <see cref="ContentSearchView" />: Tab to the row of an object held at the top over its matches leads to its own place.
	/// </summary>
	[AvaloniaTest]
	public void Tab_To_The_Held_Row_Of_An_Object_Leads_To_Its_Place()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut, height: 300.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 5),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100)));

		Dispatcher
			.UIThread
			.RunJobs();

		ListBox list = sut.ContentSearchResults;

		ContentSearchRowViewModelBase row = viewModel.Results.Rows[6];

		// Tab comes back to the row that had the focus last.
		window.Click(list.ContainerFromItem(row)!);

		sut
			.ContentSearchClose
			.Focus();

		list.Scroll!.Offset = new Vector(0.0, 1000.0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		list.ContainerFromItem(row)!.IsFocused
			.Should()
			.BeTrue();

		FindTop(list, viewModel.Results.Rows[7])
			.Should()
			.Be(list.ContainerFromItem(row)!.Bounds.Height);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.ToggleExpandedCommand" />: the object at the top of the list stays there as it is
	/// collapsed and expanded again, though the selected row lies far below it.
	/// </summary>
	[AvaloniaTest]
	public void ToggleExpandedCommand_Leaves_The_List_Away_From_The_Selected_Row()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		ContentSearchView sut = new() { DataContext = viewModel };

		HeadlessWindow.Show(sut, height: 200.0);

		viewModel
			.Results
			.Begin(TextQueryFactory.CreateTextQuery());

		viewModel
			.Results
			.Add(SearchResultFactory.CreateContentSearchReport(
				ContentSearchState.Completed,
				SearchResultFactory.CreateObjectSearchResult(matchCount: 5),
				SearchResultFactory.CreateObjectSearchResult(matchCount: 100)));

		ListBox list = sut.ContentSearchResults;

		list.SelectedIndex = 80;

		Dispatcher
			.UIThread
			.RunJobs();

		list.Scroll!.Offset = default;

		Dispatcher
			.UIThread
			.RunJobs();

		object first = viewModel.Results.Rows[0];

		// Act
		viewModel
			.Results
			.ToggleExpandedCommand
			.Execute(first);

		Dispatcher
			.UIThread
			.RunJobs();

		double offsetCollapsed = list.Scroll.Offset.Y;

		viewModel
			.Results
			.ToggleExpandedCommand
			.Execute(first);

		Dispatcher
			.UIThread
			.RunJobs();

		double offsetExpanded = list.Scroll.Offset.Y;

		// Assert
		offsetCollapsed
			.Should()
			.Be(0.0);

		offsetExpanded
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="ContentSearchView" />: the undo keys bring no text back into the search box, as it may come from a file whose
	/// contents are hidden by then.
	/// </summary>
	[AvaloniaTest]
	public void Undo_In_The_Box_Brings_No_Text_Back()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		ContentSearchViewModel viewModel = mock.Create<ContentSearchViewModel>();

		viewModel.Text = "needle";

		ContentSearchView sut = new() { DataContext = viewModel };

		Window window = HeadlessWindow.Show(sut);

		sut
			.ContentSearchInput
			.Focus();

		sut
			.ContentSearchInput
			.SelectAll();

		window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);

		string? deleted = viewModel.Text;

		// Ctrl+Z, or ⌘+Z on macOS
		RawInputModifiers modifiers = OperatingSystem.IsMacOS()
			? RawInputModifiers.Meta
			: RawInputModifiers.Control;

		// Act
		window.KeyPressQwerty(PhysicalKey.Z, modifiers);

		// Assert
		deleted
			.Should()
			.BeEmpty();

		viewModel.Text
			.Should()
			.BeEmpty();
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
	/// Returns the grid that the template of a row builds.
	/// </summary>
	private static Grid FindRowGrid(Control row)
	{
		return row
			.GetVisualDescendants()
			.OfType<Grid>()
			.First();
	}

	/// <summary>
	/// Distance from the top edge of the list to the top edge of a shown row.
	/// </summary>
	private static double FindTop(ListBox list, ContentSearchRowViewModelBase row)
	{
		return list
			.ContainerFromItem(row)!
			.TranslatePoint(default, (Visual)list.Scroll!)!
			.Value
			.Y;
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

	/// <summary>
	/// Reads every text the elements of a list hold: the shown one, its runs, the tip and the name for UI Automation.
	/// </summary>
	private static IEnumerable<string> ReadTexts(ListBox list)
	{
		foreach (Control control in list.GetVisualDescendants().OfType<Control>())
		{
			yield return ControlAutomationPeer.CreatePeerForElement(control).GetName() ?? string.Empty;

			yield return ToolTip.GetTip(control) as string ?? string.Empty;

			if (control is TextBlock textBlock)
			{
				yield return textBlock.Text ?? string.Empty;

				yield return textBlock.Inlines?.Text ?? string.Empty;
			}

			if (control is HyperlinkButton hyperlink)
			{
				yield return hyperlink.NavigateUri?.ToString() ?? string.Empty;
			}
		}
	}
	#endregion
}
