using AwesomeAssertions;
using DataOrganizer.Shared.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="EnumerableExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class EnumerableExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="EnumerableExtensions.AsNotNull{T}(T[])" />: an array that is there is handed on as it is.
	/// </summary>
	[Test]
	public void AsNotNull_Hands_On_An_Array_That_Is_There()
	{
		// Arrange
		int[] source = [1, 2];

		// Act
		int[] result = source.AsNotNull();

		// Assert
		result
			.Should()
			.BeSameAs(source);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.AsNotNull{T}(T[])" />: a null array is handed on as an empty one.
	/// </summary>
	[Test]
	public void AsNotNull_Turns_A_Null_Array_Into_An_Empty_One()
	{
		// Arrange
		int[]? source = null;

		// Act
		int[] result = source.AsNotNull();

		// Assert
		result
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.Flatten{T}" />: the children of an item are asked for only when the walk goes on past
	/// it, so a consumer that stops early asks for none.
	/// </summary>
	[Test]
	public void Flatten_Asks_For_The_Children_Of_An_Item_Only_When_The_Walk_Goes_On()
	{
		// Arrange
		List<int> asked = [];

		int[] roots = [1, 2];

		// Act
		int[] result = [.. roots
			.Flatten(x =>
			{
				asked.Add(x);

				return [x * 10];
			})
			.Take(1)];

		// Assert
		result
			.Should()
			.Equal(2);

		asked
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.Flatten{T}" />: lists the items in the order of the walk, the last root first, every
	/// item before its children and the last child first.
	/// </summary>
	[Test]
	public void Flatten_Lists_The_Items_In_The_Order_Of_The_Walk()
	{
		// Arrange
		Dictionary<int, int[]> children = new()
		{
			[1] = [3, 4],
			[4] = [5]
		};

		int[] roots = [1, 2];

		// Act
		int[] result = [.. roots.Flatten(x => children.TryGetValue(x, out int[]? found) ? found : [])];

		// Assert
		result
			.Should()
			.Equal(2, 1, 4, 5, 3);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.ForEach{T}" />: the action runs on each item, in the order of the sequence.
	/// </summary>
	[Test]
	public void ForEach_Runs_The_Action_On_Each_Item()
	{
		// Arrange
		List<int> seen = [];

		int[] source = [1, 2, 3];

		// Act
		source.ForEach(seen.Add);

		// Assert
		seen
			.Should()
			.Equal(1, 2, 3);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.ForEachAsync{T}(IEnumerable{T}, Action{T}, int, CancellationToken)" />:
	/// a degree of parallelism that is not positive is refused instead of reaching the loop.
	/// </summary>
	[Test]
	public async Task ForEachAsync_Refuses_A_Degree_Of_Parallelism_That_Is_Not_Positive()
	{
		// Arrange
		int[] source = [1, 2, 3];

		// Act
		Func<Task> act = () => source.ForEachAsync(_ => { }, maxDegreeOfParallelism: -1);

		// Assert
		await act
			.Should()
			.ThrowAsync<ArgumentOutOfRangeException>();
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.ForEachAsync{T}(IEnumerable{T}, Func{T, Task})" />: the action runs on each item.
	/// </summary>
	[Test]
	public async Task ForEachAsync_Runs_The_Action_On_Each_Item()
	{
		// Arrange
		ConcurrentBag<int> seen = [];

		int[] source = [1, 2, 3];

		// Act
		await source.ForEachAsync(x =>
		{
			seen.Add(x);

			return Task.CompletedTask;
		});

		// Assert
		seen
			.Should()
			.BeEquivalentTo([1, 2, 3]);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.ForEachAsync{T}(IEnumerable{T}, Action{T}, int, CancellationToken)" />: the action
	/// runs on each item within the degree of parallelism.
	/// </summary>
	[Test]
	public async Task ForEachAsync_Runs_The_Action_On_Each_Item_Within_The_Degree_Of_Parallelism()
	{
		// Arrange
		ConcurrentBag<int> seen = [];

		int[] source = [1, 2, 3];

		// Act
		await source.ForEachAsync(seen.Add, maxDegreeOfParallelism: 2);

		// Assert
		seen
			.Should()
			.BeEquivalentTo([1, 2, 3]);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.ForEachWithIndex{T}" />: invokes the action with each element and its index.
	/// </summary>
	[Test]
	public void ForEachWithIndex_Invokes_Action_With_Element_And_Index()
	{
		// Arrange
		string[] source = ["a", "b", "c"];

		List<Visit> visited = [];

		// Act
		source.ForEachWithIndex((item, index) => visited.Add(new(item, index)));

		// Assert
		visited
			.Should()
			.Equal(
				new Visit("a", 0),
				new Visit("b", 1),
				new Visit("c", 2));
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.JoinAsString{T}" />: an empty sequence gets no trailing separator.
	/// </summary>
	[Test]
	public void JoinAsString_Adds_No_Trailing_Separator_To_An_Empty_Sequence()
	{
		// Arrange
		int[] source = [];

		// Act
		string result = source.JoinAsString("-", addSeparatorToEnd: true);

		// Assert
		result
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.JoinAsString{T}" />: appends a trailing separator when requested.
	/// </summary>
	[Test]
	public void JoinAsString_Appends_Trailing_Separator_When_Requested()
	{
		// Arrange
		int[] source = [1, 2];

		// Act
		string result = source.JoinAsString("-", addSeparatorToEnd: true);

		// Assert
		result
			.Should()
			.Be("1-2-");
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.JoinAsString{T}" />: joins the items with the separator between them.
	/// </summary>
	[Test]
	public void JoinAsString_Joins_Items_With_Separator()
	{
		// Arrange
		int[] source = [1, 2, 3];

		// Act
		string result = source.JoinAsString(", ");

		// Assert
		result
			.Should()
			.Be("1, 2, 3");
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.JoinAsString{T}" />: returns an empty string for a null sequence.
	/// </summary>
	[Test]
	public void JoinAsString_Returns_Empty_For_Null_Sequence()
	{
		// Arrange
		int[]? source = null;

		// Act
		string result = source!.JoinAsString(", ");

		// Assert
		result
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.OrderBySequenceKeepSource{T, TOrdered}" />: appends source items missing from the ordering sequence at the end.
	/// </summary>
	[Test]
	public void OrderBySequenceKeepSource_Appends_Unmatched_Source_Items_At_End()
	{
		// Arrange
		Item a = new(1, "a");

		Item b = new(2, "b");

		Item c = new(3, "c");

		Item[] source = [a, b, c];

		int[] ordered = [3, 1];

		// Act
		IEnumerable<Item> result = source.OrderBySequenceKeepSource(ordered, x => x.Id);

		// Assert
		result
			.Should()
			.Equal(c, a, b);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.OrderBySequenceKeepSource{T, TOrdered}" />: ignores ordering keys that are absent from the source.
	/// </summary>
	[Test]
	public void OrderBySequenceKeepSource_Ignores_Ordered_Keys_Missing_From_Source()
	{
		// Arrange
		Item a = new(1, "a");

		Item b = new(2, "b");

		Item[] source = [a, b];

		int[] ordered = [5, 2, 1];

		// Act
		IEnumerable<Item> result = source.OrderBySequenceKeepSource(ordered, x => x.Id);

		// Assert
		result
			.Should()
			.Equal(b, a);
	}

	/// <summary>
	/// <see cref="EnumerableExtensions.OrderBySequenceKeepSource{T, TOrdered}" />: the source is read once.
	/// </summary>
	[Test]
	public void OrderBySequenceKeepSource_Reads_The_Source_Once()
	{
		// Arrange
		int reads = 0;

		int[] ordered = [2];

		IEnumerable<Item> ReadSource()
		{
			reads++;

			yield return new(1, "a");

			yield return new(2, "b");
		}

		// Act
		_ = ReadSource()
			.OrderBySequenceKeepSource(ordered, x => x.Id)
			.ToArray();

		// Assert
		reads
			.Should()
			.Be(1);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Item with an ordering key and a label for sequence-ordering tests.
	/// </summary>
	/// <param name="Id">Ordering key.</param>
	/// <param name="Name">Label of the item.</param>
	private sealed record Item(int Id, string Name);

	/// <summary>
	/// A call of the action of <see cref="EnumerableExtensions.ForEachWithIndex{T}" />.
	/// </summary>
	/// <param name="Item">Element the call gets.</param>
	/// <param name="Index">Index the call gets.</param>
	private sealed record Visit(string Item, int Index);
	#endregion
}
