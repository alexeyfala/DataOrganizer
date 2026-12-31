using AwesomeAssertions;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels.ContentSearch;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="ContentSearchRowCollection" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchRowCollectionTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearchRowCollection.AddRange" />: the rows come to the end with one event, and none is raised
	/// without rows.
	/// </summary>
	[Test]
	public void AddRange_Raises_One_Event()
	{
		// Arrange
		ContentSearchRowViewModelBase[] rows = CreateRows(3);

		List<NotifyCollectionChangedEventArgs> events = [];

		ContentSearchRowCollection sut = [];

		sut.AddRange(rows[..1]);

		sut.CollectionChanged += (_, e) => events.Add(e);

		// Act
		sut.AddRange(rows[1..]);

		sut.AddRange([]);

		// Assert
		sut
			.Should()
			.Equal(rows);

		events.Select(static x => x.Action)
			.Should()
			.Equal(NotifyCollectionChangedAction.Add);

		events[0].NewStartingIndex
			.Should()
			.Be(1);

		events[0].NewItems!.Cast<ContentSearchRowViewModelBase>()
			.Should()
			.Equal(rows[1..]);
	}

	/// <summary>
	/// <see cref="ContentSearchRowCollection.InsertRange" />: the rows come before the one at the index with one event.
	/// </summary>
	[Test]
	public void InsertRange_Raises_One_Event()
	{
		// Arrange
		ContentSearchRowViewModelBase[] rows = CreateRows(4);

		List<NotifyCollectionChangedEventArgs> events = [];

		ContentSearchRowCollection sut = [];

		sut.AddRange([rows[0], rows[3]]);

		sut.CollectionChanged += (_, e) => events.Add(e);

		// Act
		sut.InsertRange(1, rows[1..3]);

		// Assert
		sut
			.Should()
			.Equal(rows);

		events.Select(static x => x.Action)
			.Should()
			.Equal(NotifyCollectionChangedAction.Add);

		events[0].NewStartingIndex
			.Should()
			.Be(1);

		events[0].NewItems!.Cast<ContentSearchRowViewModelBase>()
			.Should()
			.Equal(rows[1..3]);
	}

	/// <summary>
	/// <see cref="ContentSearchRowCollection.RemoveAll" />: the last rows leave as a removal, not as a reset.
	/// </summary>
	[Test]
	public void RemoveAll_Raises_No_Reset_When_No_Row_Stays()
	{
		// Arrange
		List<NotifyCollectionChangedEventArgs> events = [];

		ContentSearchRowCollection sut = [];

		sut.AddRange(CreateRows(3));

		sut.CollectionChanged += (_, e) => events.Add(e);

		// Act
		sut.RemoveAll(static _ => true);

		// Assert
		sut
			.Should()
			.BeEmpty();

		events.Select(static x => x.Action)
			.Should()
			.Equal(NotifyCollectionChangedAction.Remove);
	}

	/// <summary>
	/// <see cref="ContentSearchRowCollection.RemoveAll" />: neighbours leave with one event, and the rows between them stay.
	/// </summary>
	[Test]
	public void RemoveAll_Raises_One_Event_For_Neighbours()
	{
		// Arrange
		ContentSearchRowViewModelBase[] rows = CreateRows(6);

		ContentSearchRowViewModelBase[] kept = [rows[0], rows[3]];

		List<NotifyCollectionChangedEventArgs> events = [];

		ContentSearchRowCollection sut = [];

		sut.AddRange(rows);

		sut.CollectionChanged += (_, e) => events.Add(e);

		// Act
		sut.RemoveAll(x => !kept.Contains(x));

		// Assert
		sut
			.Should()
			.Equal(kept);

		events.Select(static x => x.Action)
			.Should()
			.Equal(NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Remove);

		events.Select(static x => x.OldStartingIndex)
			.Should()
			.Equal(4, 1);

		events.Select(static x => x.OldItems!.Count)
			.Should()
			.Equal(2, 2);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates rows of objects without matches.
	/// </summary>
	private static ContentSearchRowViewModelBase[] CreateRows(int count)
	{
		return
		[
			.. Enumerable
				.Range(0, count)
				.Select(static _ => new FoundObjectRowViewModel(SearchResultFactory.CreateObjectSearchResult(), TextQueryFactory.CreateTextQuery()))
		];
	}
	#endregion
}
