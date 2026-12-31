using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels.ContentSearch;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="ContentSearchResultsViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchResultsViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Add" />: the rows of the groups and of the notes do not add to the matches of a
	/// dataset.
	/// </summary>
	[Test]
	public void Add_Counts_Each_Found_Record_Once()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
		[
			SearchResultFactory.CreateRecordMatch(group: SearchResultFactory.CreateFoundGroup(), noteMatch: SearchResultFactory.CreateTextMatch())
		])));

		// Assert
		sut.Rows
			.Should()
			.HaveCount(4);

		sut.Totals!.Matches
			.Should()
			.Be(1);

		sut.Rows.OfType<FoundObjectRowViewModel>().Select(static x => x.MatchCount)
			.Should()
			.Equal(1);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Add" />: a value the search has read as open comes hidden when the open editor
	/// of its dataset hides it.
	/// </summary>
	[Test]
	public void Add_Hides_A_Value_Hidden_In_The_Editor([Values] bool isHiddenInEditor)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		// Holds its recipients strongly, so the recipient made here lives through the test.
		StrongReferenceMessenger messenger = new();

		messenger.Register<DatasetRecordsMessage>(new object(), (_, message) =>
		{
			if (message.FileId == dataset.Id)
			{
				message.Reply([CreateRecord(isHiddenInEditor)]);
			}
		});

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance<IMessenger>(messenger));

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
			dataset,
			matches: [SearchResultFactory.CreateRecordMatch()])));

		// Assert
		sut.Rows.OfType<RecordRowViewModelBase>().Select(static x => x.IsHidden)
			.Should()
			.Equal(isHiddenInEditor);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Add" />: each object found heads its matches, and every portion adds to the
	/// numbers.
	/// </summary>
	[Test]
	public void Add_Shows_And_Counts_The_Results()
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			SearchResultFactory.CreateObjectSearchResult(first, matchCount: 2),
			SearchResultFactory.CreateObjectSearchResult(),
			SearchResultFactory.CreateObjectSearchResult(status: ObjectSearchStatus.Closed)));

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(status: ObjectSearchStatus.Unreadable),
			SearchResultFactory.CreateObjectSearchResult(second, matchCount: 1)));

		// Assert
		sut.Rows.Select(static x => x.Name)
			.Should()
			.Equal(first.Name, "needle 1", "needle 2", second.Name, "needle 1");

		sut.Totals!.Matches
			.Should()
			.Be(3);

		sut.Totals.MatchingObjects
			.Should()
			.Be(2);

		sut.Totals.Searched
			.Should()
			.Be(3);

		sut.Totals.Closed
			.Should()
			.Be(1);

		sut.Totals.Unreadable
			.Should()
			.Be(1);

		sut.Totals.State
			.Should()
			.Be(ContentSearchState.Completed);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Add" />: contents hidden after the search looked at them get no rows.
	/// </summary>
	[Test]
	public void Add_Shows_No_Contents_Hidden_Meanwhile()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(file, matchCount: 2)));

		// Assert
		sut.Rows
			.Should()
			.BeEmpty();

		sut.Totals!.Matches
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Begin" />: a new search takes the results of the previous one off the list
	/// at once.
	/// </summary>
	[Test]
	public void Begin_Forgets_The_Previous_Results()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 2),
			SearchResultFactory.CreateObjectSearchResult(status: ObjectSearchStatus.Closed),
			SearchResultFactory.CreateObjectSearchResult(status: ObjectSearchStatus.Unreadable)));

		// Act
		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Assert
		sut.Rows
			.Should()
			.BeEmpty();

		sut.Totals
			.Should()
			.BeEquivalentTo(new
			{
				Closed = 0,
				Matches = 0,
				MatchingObjects = 0,
				Searched = 0,
				State = ContentSearchState.Running,
				Unreadable = 0
			});
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.CollapseAllCommand" />: only the objects stay in the list, of the later
	/// results too, with the numbers as they were; the results of the next search come expanded.
	/// </summary>
	[Test]
	public void CollapseAllCommand_Holds_Until_The_Next_Search()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 2)));

		// Act
		sut
			.CollapseAllCommand
			.Execute(null);

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 3)));

		ContentSearchRowViewModelBase[] collapsed = [.. sut.Rows];

		int? matches = sut
			.Totals?
			.Matches;

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Assert
		collapsed
			.Should()
			.HaveCount(2);

		collapsed
			.Should()
			.AllBeOfType<FoundObjectRowViewModel>();

		matches
			.Should()
			.Be(5);

		sut.Rows
			.Should()
			.HaveCount(2);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.ExpandAllCommand" />: every object shows its matches below it, the later
	/// results too.
	/// </summary>
	[Test]
	public void ExpandAllCommand_Shows_The_Matches_Of_Every_Object()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(4)];

		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Running,
			[.. files[..3].Select(static x => SearchResultFactory.CreateObjectSearchResult(x, matchCount: 2))]));

		sut
			.CollapseAllCommand
			.Execute(null);

		sut
			.ToggleExpandedCommand
			.Execute((FoundObjectRowViewModel)sut.Rows[1]);

		// Act
		sut
			.ExpandAllCommand
			.Execute(null);

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(files[3], matchCount: 2)));

		// Assert
		sut.Rows.Select(static x => x.Name)
			.Should()
			.Equal(files.SelectMany(static x => new[] { x.Name, "needle 1", "needle 2" }));

		sut.Rows.OfType<FoundObjectRowViewModel>()
			.Should()
			.OnlyContain(static x => x.IsExpanded);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.HideOpenedValues" />: only the values that the user has opened are hidden, in a
	/// collapsed dataset too.
	/// </summary>
	[Test]
	public void HideOpenedValues_Leaves_The_Shown_Values_Open()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(matches:
		[
			SearchResultFactory.CreateRecordMatch(value: null),
			SearchResultFactory.CreateRecordMatch()
		])));

		RecordRowViewModelBase[] rows = [.. sut.Rows.OfType<RecordRowViewModelBase>()];

		rows[0].ShowValue("secret");

		sut
			.CollapseAllCommand
			.Execute(null);

		// Act
		sut.HideOpenedValues();

		// Assert
		rows.Select(static x => x.Value)
			.Should()
			.Equal(null, "needle");
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.HideValues" />: a value opened in the results is hidden as the editor hides
	/// values and shows this one hidden.
	/// </summary>
	[Test]
	public void HideValues_Hides_A_Value_Opened_In_The_Results()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		// Nobody shows the dataset yet.
		using AutoMock mock = AutoMock.GetLoose(static builder => builder.RegisterInstance<IMessenger>(new StrongReferenceMessenger()));

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
			dataset,
			matches: [SearchResultFactory.CreateRecordMatch(value: null)])));

		RecordRowViewModelBase row = sut
			.Rows
			.OfType<RecordRowViewModelBase>()
			.Single();

		row.ShowValue("needle");

		// Act
		sut.HideValues(dataset.Id, [CreateRecord(isHidden: true)]);

		// Assert
		row.Value
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.HideValues" />: a value hidden in the editor is hidden in the rows of a
	/// collapsed dataset too, and those of another dataset stay open.
	/// </summary>
	[Test]
	public void HideValues_Hides_The_Values_Of_One_Dataset()
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		FileDto other = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		// Nobody shows a dataset yet.
		using AutoMock mock = AutoMock.GetLoose(static builder => builder.RegisterInstance<IMessenger>(new StrongReferenceMessenger()));

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(dataset, matches: [SearchResultFactory.CreateRecordMatch()]),
			SearchResultFactory.CreateObjectSearchResult(other, matches: [SearchResultFactory.CreateRecordMatch()])));

		sut
			.CollapseAllCommand
			.Execute(null);

		// Act
		sut.HideValues(dataset.Id, [CreateRecord(isHidden: true)]);

		sut
			.ExpandAllCommand
			.Execute(null);

		// Assert
		sut.Rows.OfType<RecordRowViewModelBase>().Select(static x => x.IsHidden)
			.Should()
			.Equal(true, false);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.MarkChanged" />: a dataset edited during the search comes to the list marked,
	/// until the next search. A text does not: its last edits are saved as the search begins.
	/// </summary>
	[TestCase(EntityKind.Dataset, true)]
	[TestCase(EntityKind.File, false)]
	public void MarkChanged_Marks_A_Dataset_Still_To_Come(EntityKind kind, bool expected)
	{
		// Arrange
		FileDto edited = ItemDtoFactory.CreateFileDto(kind: kind);

		// Nobody shows the dataset.
		using AutoMock mock = AutoMock.GetLoose(static builder => builder.RegisterInstance<IMessenger>(new StrongReferenceMessenger()));

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		sut.MarkChanged(edited.Id);

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(edited, matchCount: 1)));

		bool[] marks = [.. sut.Rows.OfType<FoundObjectRowViewModel>().Select(static x => x.IsChangedAfterSearch)];

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Assert
		marks
			.Should()
			.Equal(expected);

		sut.IsChanged(edited.Id)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.MarkChanged" />: only the edited object is marked, one that is not in the
	/// list is left alone.
	/// </summary>
	[Test]
	public void MarkChanged_Marks_The_Edited_Object()
	{
		// Arrange
		FileDto edited = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(edited, matchCount: 1),
			SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		// Act
		sut.MarkChanged(edited.Id);

		sut.MarkChanged(Guid.NewGuid());

		// Assert
		sut.Rows.OfType<FoundObjectRowViewModel>().Select(static x => x.IsChangedAfterSearch)
			.Should()
			.Equal(true, false);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.MarkNoteChanged" />: an object whose note was edited is marked, in the list or
	/// still to come to it, until the next search; its contents are not taken for changed, so its hidden values still open.
	/// </summary>
	[Test]
	public void MarkNoteChanged_Marks_The_Object_But_Not_Its_Contents([Values] bool isFoundBefore)
	{
		// Arrange
		FileDto edited = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		ContentSearchReport report = SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(edited, matchCount: 1));

		// Nobody shows the dataset.
		using AutoMock mock = AutoMock.GetLoose(static builder => builder.RegisterInstance<IMessenger>(new StrongReferenceMessenger()));

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		if (isFoundBefore)
		{
			sut.Add(report);
		}

		// Act
		sut.MarkNoteChanged(edited.Id);

		if (!isFoundBefore)
		{
			sut.Add(report);
		}

		bool isMarked = sut.Rows.OfType<FoundObjectRowViewModel>().Single().IsChangedAfterSearch;

		bool areContentsChanged = sut.IsChanged(edited.Id);

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(report);

		// Assert
		isMarked
			.Should()
			.BeTrue();

		areContentsChanged
			.Should()
			.BeFalse();

		sut.Rows.OfType<FoundObjectRowViewModel>().Single().IsChangedAfterSearch
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ContentSearchRowViewModelBase.Name" />: a renamed object has its new name in the list at once.
	/// </summary>
	[Test]
	public void Name_Follows_A_Renamed_Object()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		List<string?> changes = [];

		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(file, matchCount: 1)));

		sut.Rows[0].PropertyChanged += (_, e) => changes.Add(e.PropertyName);

		// Act
		file.Name = "renamed";

		// Assert
		changes
			.Should()
			.Equal(nameof(ContentSearchRowViewModelBase.Name));

		sut.Rows[0].Name
			.Should()
			.Be("renamed");
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.RemoveDeleted" />: an object deleted while the search goes on gets no rows
	/// from a later portion, and its missing contents do not count as unreadable.
	/// </summary>
	[Test]
	public void RemoveDeleted_Keeps_Later_Results_Out()
	{
		// Arrange
		FileDto found = ItemDtoFactory.CreateFileDto();

		FileDto missing = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		// Act
		sut.RemoveDeleted(new HashSet<Guid> { found.Id, missing.Id });

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(found, matchCount: 1),
			SearchResultFactory.CreateObjectSearchResult(missing, status: ObjectSearchStatus.Unreadable)));

		// Assert
		sut.Rows
			.Should()
			.BeEmpty();

		sut.Totals!.Unreadable
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.RemoveDeleted" />: a deleted object leaves the list and the numbers of the
	/// matches; what was searched stays counted.
	/// </summary>
	[Test]
	public void RemoveDeleted_Takes_The_Rows_Off()
	{
		// Arrange
		FileDto deleted = ItemDtoFactory.CreateFileDto();

		FileDto kept = ItemDtoFactory.CreateFileDto();

		FileDto unreadable = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose(static builder => builder
			.RegisterType<InlineDispatcherAccessor>()
			.As<IDispatcherAccessor>());

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(deleted, matchCount: 2),
			SearchResultFactory.CreateObjectSearchResult(kept, matchCount: 1),
			SearchResultFactory.CreateObjectSearchResult(unreadable, status: ObjectSearchStatus.Unreadable)));

		// Act
		sut.RemoveDeleted(new HashSet<Guid> { deleted.Id, unreadable.Id });

		// Assert
		sut.Rows.Select(static x => x.Item)
			.Should()
			.Equal(kept, kept);

		sut.Totals!.Matches
			.Should()
			.Be(1);

		sut.Totals.MatchingObjects
			.Should()
			.Be(1);

		sut.Totals.Searched
			.Should()
			.Be(2);

		sut.Totals.Unreadable
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.Rows" />: the files whose contents get hidden one by one leave the list
	/// together, neighbours with one event, also those hidden from the plain state by an encryption.
	/// </summary>
	[TestCase(EncryptionStatus.Decrypted)]
	[TestCase(EncryptionStatus.None)]
	public void Rows_Of_Hidden_Files_Leave_Together(EncryptionStatus status)
	{
		// Arrange
		FileDto[] hidden = [.. ItemDtoFactory.CreateFileDtos(3, encryptionStatus: status)];

		FileDto kept = ItemDtoFactory.CreateFileDto();

		List<Action> posted = [];

		List<NotifyCollectionChangedEventArgs> events = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

			dispatcher.Post(Arg.Do<Action>(posted.Add));

			builder.RegisterInstance(dispatcher);
		});

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			[.. hidden.Append(kept).Select(static x => SearchResultFactory.CreateObjectSearchResult(x, matchCount: 2))]));

		sut.Rows.CollectionChanged += (_, e) => events.Add(e);

		// Act
		foreach (FileDto file in hidden)
		{
			file.EncryptionStatus = EncryptionStatus.Encrypted;
		}

		foreach (Action action in posted)
		{
			action();
		}

		// Assert
		posted
			.Should()
			.ContainSingle();

		events
			.Should()
			.ContainSingle();

		sut.Rows.Select(static x => x.Item)
			.Should()
			.Equal(kept, kept, kept);

		sut.Totals!.Matches
			.Should()
			.Be(2);
	}

	/// <summary>
	/// <see cref="ContentSearchResultsViewModel.ToggleExpandedCommand" />: the matches of one object leave the list and come
	/// back to their places.
	/// </summary>
	[Test]
	public void ToggleExpandedCommand_Turns_One_Object_Around()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using ContentSearchResultsViewModel sut = mock.Create<ContentSearchResultsViewModel>();

		sut.Begin(TextQueryFactory.CreateTextQuery());

		sut.Add(SearchResultFactory.CreateContentSearchReport(
			ContentSearchState.Completed,
			SearchResultFactory.CreateObjectSearchResult(matchCount: 2),
			SearchResultFactory.CreateObjectSearchResult(matchCount: 1)));

		ContentSearchRowViewModelBase[] rows = [.. sut.Rows];

		// Act
		sut
			.ToggleExpandedCommand
			.Execute((FoundObjectRowViewModel)rows[0]);

		ContentSearchRowViewModelBase[] collapsed = [.. sut.Rows];

		sut
			.ToggleExpandedCommand
			.Execute((FoundObjectRowViewModel)rows[0]);

		// Assert
		collapsed
			.Should()
			.Equal(rows[0], rows[3], rows[4]);

		sut.Rows
			.Should()
			.Equal(rows);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the record that a match of the factory stands for.
	/// </summary>
	private static KeyValueRecord CreateRecord(bool isHidden)
	{
		return new()
		{
			IsHidden = isHidden,
			Key = "key",
			Value = "needle"
		};
	}
	#endregion
}
