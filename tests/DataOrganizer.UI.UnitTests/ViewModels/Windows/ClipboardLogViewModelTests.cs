using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Models;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.SystemIntegration.UnitTests.Clipboard.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.Windows;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;

namespace DataOrganizer.UI.UnitTests.ViewModels.Windows;

/// <summary>
/// Tests of <see cref="ClipboardLogViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class ClipboardLogViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: the type filter and the search query combine (AND).
	/// </summary>
	[Test]
	public void ActiveFilter_Combines_With_Search()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([ClipboardEntryFactory.CreateTextEntry("apple", [1]), ClipboardEntryFactory.CreateUrlEntry("https://apple.com", [2]), ClipboardEntryFactory.CreateImageEntry(hash: [3])]);

			builder.RegisterInstance(clipboardLog);

			// The search typed here waits for its pause, which does not come here.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act — set the query first (its trigger is debounced, so it does not refresh synchronously),
		// then flip the type filter to force a single refresh that reads both predicates.
		sut.SearchText = "banana";

		sut.ActiveFilter = ClipboardLogEntryFilter.Text;

		// Assert — the only text entry ("apple") fails the "banana" query, so nothing matches both.
		sut.VisibleEntries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel.ActiveFilter" />: a chosen filter is kept for the session.
	/// </summary>
	[Test]
	public void ActiveFilter_Is_Written_To_The_Session_State()
	{
		// Arrange
		ClipboardLogSessionState sessionState = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);

			builder.RegisterInstance<IClipboardLogSessionState>(sessionState);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act
		sut.ActiveFilter = ClipboardLogEntryFilter.Files;

		// Assert
		sessionState.ActiveFilter
			.Should()
			.Be(ClipboardLogEntryFilter.Files);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: setting <c>ActiveFilter</c> narrows <c>VisibleEntries</c>
	/// to the matching payload type.
	/// </summary>
	[Test]
	public void ActiveFilter_Narrows_VisibleEntries_To_Matching_Type()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([ClipboardEntryFactory.CreateTextEntry("apple", [1]), ClipboardEntryFactory.CreateUrlEntry("https://apple.com", [2]), ClipboardEntryFactory.CreateImageEntry(hash: [3])]);

			builder.RegisterInstance(clipboardLog);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act
		sut.ActiveFilter = ClipboardLogEntryFilter.Text;

		// Assert — the URL and image are filtered out.
		sut.VisibleEntries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ClipboardTextEntry>();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: a blank query matches every entry, including
	/// pinned entries and ones without searchable text (e.g. images).
	/// </summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public void BuildSearchPredicate_Blank_Query_Matches_Everything(string? query)
	{
		// Arrange
		Func<ClipboardLogEntryBase, bool> predicate = ClipboardLogViewModel.BuildSearchPredicate(query);

		// Act, Assert
		predicate(ClipboardEntryFactory.CreateTextEntry("anything", [1]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreatePinnedTextEntry("pinned", [2]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateImageEntry(hash: [3]))
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: a non-blank query matches by <c>SearchableText</c>
	/// case-insensitively, applies to pinned entries, and excludes entries without searchable text.
	/// </summary>
	[Test]
	public void BuildSearchPredicate_NonBlank_Query_Matches_By_SearchableText()
	{
		// Arrange
		Func<ClipboardLogEntryBase, bool> predicate = ClipboardLogViewModel.BuildSearchPredicate("App");

		// Act, Assert
		predicate(ClipboardEntryFactory.CreateTextEntry("Application", [1]))
			.Should()
			.BeTrue();

		// Case-insensitive.
		predicate(ClipboardEntryFactory.CreateTextEntry("an apple", [2]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateTextEntry("banana", [3]))
			.Should()
			.BeFalse();

		// The filter applies to pinned entries too.
		predicate(ClipboardEntryFactory.CreatePinnedTextEntry("banana", [4]))
			.Should()
			.BeFalse();

		// Images have no searchable text, so they are hidden while searching.
		predicate(ClipboardEntryFactory.CreateImageEntry(hash: [5]))
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: <see cref="ClipboardLogEntryFilter.All" /> matches every payload type.
	/// </summary>
	[Test]
	public void BuildTypePredicate_All_Matches_Everything()
	{
		// Arrange
		Func<ClipboardLogEntryBase, bool> predicate = ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.All);

		// Act, Assert
		predicate(ClipboardEntryFactory.CreateTextEntry("text", [1]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateUrlEntry("https://example.com", [2]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateImageEntry(hash: [3]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateFilesEntry(hash: [4]))
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: each non-text filter matches only its own payload type.
	/// </summary>
	[Test]
	public void BuildTypePredicate_Matches_Only_Its_Own_Type()
	{
		// Arrange
		ClipboardLogEntryBase url = ClipboardEntryFactory.CreateUrlEntry("https://example.com", [1]);

		ClipboardLogEntryBase image = ClipboardEntryFactory.CreateImageEntry(hash: [2]);

		ClipboardLogEntryBase files = ClipboardEntryFactory.CreateFilesEntry(hash: [3]);

		// Act, Assert
		ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Url)(url)
			.Should()
			.BeTrue();

		ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Url)(image)
			.Should()
			.BeFalse();

		ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Image)(image)
			.Should()
			.BeTrue();

		ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Image)(files)
			.Should()
			.BeFalse();

		ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Files)(files)
			.Should()
			.BeTrue();

		ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Files)(url)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: the <see cref="ClipboardLogEntryFilter.Text" /> filter matches plain text
	/// but excludes URLs (which have their own filter).
	/// </summary>
	[Test]
	public void BuildTypePredicate_Text_Excludes_Url()
	{
		// Arrange
		Func<ClipboardLogEntryBase, bool> predicate = ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Text);

		// Act, Assert
		predicate(ClipboardEntryFactory.CreateTextEntry("text", [1]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateUrlEntry("https://example.com", [2]))
			.Should()
			.BeFalse();

		predicate(ClipboardEntryFactory.CreateImageEntry(hash: [3]))
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: the <see cref="ClipboardLogEntryFilter.Url" /> filter matches a link but not
	/// plain text.
	/// </summary>
	[Test]
	public void BuildTypePredicate_Url_Excludes_Text()
	{
		// Arrange
		Func<ClipboardLogEntryBase, bool> predicate = ClipboardLogViewModel.BuildTypePredicate(ClipboardLogEntryFilter.Url);

		// Act, Assert
		predicate(ClipboardEntryFactory.CreateUrlEntry("https://example.com", [1]))
			.Should()
			.BeTrue();

		predicate(ClipboardEntryFactory.CreateTextEntry("text", [2]))
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: Clear is disabled when only pinned entries remain.
	/// </summary>
	[Test]
	public void ClearCommand_Is_Disabled_When_Only_Pinned()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([ClipboardEntryFactory.CreatePinnedTextEntry("p", [1])]);

			builder.RegisterInstance(clipboardLog);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act, Assert
		sut.ClearCommand
			.CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: Clear is enabled while an unpinned entry exists.
	/// </summary>
	[Test]
	public void ClearCommand_Is_Enabled_With_Unpinned()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([ClipboardEntryFactory.CreatePinnedTextEntry("p", [1]), ClipboardEntryFactory.CreateTextEntry("u", [2])]);

			builder.RegisterInstance(clipboardLog);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act, Assert
		sut.ClearCommand
			.CanExecute(null)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel(IClipboardLogService, IClipboardLogSessionState, IDispatcherAccessor, ILogger, IMessenger, IProcessLauncher, TimeProvider)" />:
	/// a new view model starts from the filter kept for the session.
	/// </summary>
	[Test]
	public void Constructor_Starts_From_The_Filter_Of_The_Session()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			ClipboardLogSessionState sessionState = new() { ActiveFilter = ClipboardLogEntryFilter.Image };

			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);

			builder.RegisterInstance<IClipboardLogSessionState>(sessionState);
		});

		// Act
		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Assert
		sut.ActiveFilter
			.Should()
			.Be(ClipboardLogEntryFilter.Image);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: search is disabled for image and file filters (no searchable text)
	/// and enabled for the rest.
	/// </summary>
	[TestCase(ClipboardLogEntryFilter.All, true)]
	[TestCase(ClipboardLogEntryFilter.Text, true)]
	[TestCase(ClipboardLogEntryFilter.Url, true)]
	[TestCase(ClipboardLogEntryFilter.Image, false)]
	[TestCase(ClipboardLogEntryFilter.Files, false)]
	public void IsSearchEnabled_Reflects_Whether_Filter_Has_Searchable_Text(ClipboardLogEntryFilter filter, bool expected)
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act
		sut.ActiveFilter = filter;

		// Assert
		sut.IsSearchEnabled
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel.OpenUrlCommand" />: an entry that is not a link opens nothing, even when its
	/// text looks like one.
	/// </summary>
	[Test]
	public void OpenUrlCommand_Ignores_An_Entry_That_Is_Not_A_Link()
	{
		// Arrange
		IProcessLauncher processLauncher = Substitute.For<IProcessLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);

			builder.RegisterInstance(processLauncher);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act
		sut
			.OpenUrlCommand
			.Execute(ClipboardEntryFactory.CreateTextEntry("https://example.com/", [1]));

		// Assert
		processLauncher
			.DidNotReceive()
			.OpenWithShell(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel.OpenUrlCommand" />: the URL of a link entry is opened by the program the operating
	/// system assigns to it.
	/// </summary>
	[Test]
	public void OpenUrlCommand_Opens_The_Url_Of_A_Link_Entry()
	{
		// Arrange
		const string url = "https://example.com/";

		IProcessLauncher processLauncher = Substitute.For<IProcessLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);

			builder.RegisterInstance(processLauncher);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act
		sut
			.OpenUrlCommand
			.Execute(ClipboardEntryFactory.CreateUrlEntry(url));

		// Assert
		processLauncher
			.Received(1)
			.OpenWithShell(url);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel.OpenUrlCommand" />: a link that fails to open does not break the command.
	/// </summary>
	[Test]
	public void OpenUrlCommand_Swallows_A_Failure_To_Open_The_Url()
	{
		// Arrange
		const string url = "https://example.com/";

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			IProcessLauncher processLauncher = Substitute.For<IProcessLauncher>();

			clipboardLog
				.Entries
				.Returns([]);

			processLauncher
				.When(x => x.OpenWithShell(url))
				.Throw(new Win32Exception());

			builder.RegisterInstance(clipboardLog);

			builder.RegisterInstance(processLauncher);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act
		Action act = () => sut.OpenUrlCommand.Execute(ClipboardEntryFactory.CreateUrlEntry(url));

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel.SearchText" />: a changed query narrows <c>VisibleEntries</c> only after its pause.
	/// </summary>
	[Test]
	public void SearchText_Narrows_VisibleEntries_After_Its_Pause()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		FakeTimeProvider time = new();

		ClipboardTextEntry apple = ClipboardEntryFactory.CreateTextEntry("apple", [1]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([apple, ClipboardEntryFactory.CreateTextEntry("banana", [2])]);

			builder.RegisterInstance(clipboardLog);

			builder.RegisterInstance<TimeProvider>(time);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		sut.SearchText = "apple";

		int countBeforeThePause = sut
			.VisibleEntries
			.Count;

		// Act
		time.Advance(TimeSpan.FromMilliseconds(500));

		// Assert
		countBeforeThePause
			.Should()
			.Be(2);

		sut.VisibleEntries
			.Should()
			.Equal(apple);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: switching to a non-searchable filter stashes and empties the query
	/// (so a leftover search does not leave the list empty), then restores it on return to a searchable filter.
	/// </summary>
	[Test]
	public void Switching_To_NonSearchable_Filter_Stashes_And_Restores_SearchText()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);

			// The search typed here waits for its pause, which does not come here.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		sut.SearchText = "query";

		// Act — enter a non-searchable filter: the query is stashed and the box emptied.
		sut.ActiveFilter = ClipboardLogEntryFilter.Image;

		// Assert
		sut.SearchText
			.Should()
			.BeNull();

		// Act — a second non-searchable filter must not overwrite the stash.
		sut.ActiveFilter = ClipboardLogEntryFilter.Files;

		// Act — return to a searchable filter: the query is restored.
		sut.ActiveFilter = ClipboardLogEntryFilter.Text;

		// Assert
		sut.SearchText
			.Should()
			.Be("query");
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: toggling a pin delegates to the history service.
	/// </summary>
	[Test]
	public void TogglePin_Delegates_To_Service()
	{
		// Arrange
		IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboardLog
				.Entries
				.Returns([]);

			builder.RegisterInstance(clipboardLog);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		ClipboardTextEntry entry = ClipboardEntryFactory.CreateTextEntry("a", [1]);

		// Act
		sut
			.TogglePinCommand
			.Execute(entry);

		// Assert
		clipboardLog
			.Received(1)
			.TogglePin(entry);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: with no search query, <c>VisibleEntries</c> mirrors all history entries.
	/// </summary>
	[Test]
	public void VisibleEntries_Mirrors_All_Entries_Without_Search()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns([ClipboardEntryFactory.CreateTextEntry("apple", [1]), ClipboardEntryFactory.CreateTextEntry("banana", [2]), ClipboardEntryFactory.CreateImageEntry(hash: [3])]);

			builder.RegisterInstance(clipboardLog);
		});

		// Act
		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Assert
		sut.VisibleEntries
			.Should()
			.HaveCount(3);
	}

	/// <summary>
	/// <see cref="ClipboardLogViewModel" />: a new entry inserted below the pinned block keeps its
	/// source position in <c>VisibleEntries</c>.
	/// </summary>
	[Test]
	public void VisibleEntries_New_Entry_Below_Pinned_Keeps_Source_Order()
	{
		// Arrange
		SynchronizationContext.SetSynchronizationContext(null);

		ClipboardTextEntry pinned = ClipboardEntryFactory.CreatePinnedTextEntry("pinned", [1]);

		ClipboardTextEntry older = ClipboardEntryFactory.CreateTextEntry("older", [2]);

		ObservableCollection<ClipboardLogEntryBase> entries = [pinned, older];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogService clipboardLog = Substitute.For<IClipboardLogService>();

			clipboardLog
				.Entries
				.Returns(entries);

			builder.RegisterInstance(clipboardLog);
		});

		ClipboardLogViewModel sut = mock.Create<ClipboardLogViewModel>();

		// Act — mimic the service: insert the new entry just below the pinned block.
		ClipboardTextEntry fresh = ClipboardEntryFactory.CreateTextEntry("fresh", [3]);

		entries.Insert(1, fresh);

		// Assert
		sut.VisibleEntries
			.Should()
			.ContainInOrder(pinned, fresh, older);
	}
	#endregion
}
