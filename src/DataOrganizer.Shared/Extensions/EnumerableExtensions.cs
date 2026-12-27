using Cysharp.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.Extensions;

/// <summary>
/// Walks, iterates, joins and orders sequences, and turns a missing sequence into an empty one.
/// </summary>
public static class EnumerableExtensions
{
	#region Methods
	/// <summary>
	/// Checks an array for null, if the condition is true, returns an empty array.
	/// </summary>
	public static T[] AsNotNull<T>(this T[]? sequence) => sequence ?? [];

	/// <summary>
	/// Walks the trees under <paramref name="roots" /> depth first: the last root first, every item before its children
	/// and the last child first; the children of an item are taken when the walk reaches it.
	/// </summary>
	public static IEnumerable<T> Flatten<T>(this IEnumerable<T> roots, Func<T, IEnumerable<T>> getChildren)
	{
		Stack<T> stack = new(roots);

		while (stack.Count > 0)
		{
			T item = stack.Pop();

			yield return item;

			foreach (T child in getChildren(item))
			{
				stack.Push(child);
			}
		}
	}

	/// <summary>
	/// Walks the trees under <paramref name="roots" /> depth first in their order: the first root first, every item before
	/// its children and the first child first; the children of an item are taken when the walk reaches it.
	/// </summary>
	public static IEnumerable<T> FlattenInOrder<T>(this IEnumerable<T> roots, Func<T, IEnumerable<T>> getChildren)
	{
		Stack<T> stack = new(roots.Reverse());

		while (stack.Count > 0)
		{
			T item = stack.Pop();

			yield return item;

			foreach (T child in getChildren(item).Reverse())
			{
				stack.Push(child);
			}
		}
	}

	/// <summary>
	/// Performs the specified action on each element of the sequence.
	/// </summary>
	public static IEnumerable<T> ForEach<T>(this IEnumerable<T> sequence, Action<T> action)
	{
		foreach (T item in sequence.AsNotNull())
		{
			action(item);
		}

		return sequence;
	}

	/// <summary>
	/// Performs the action on each element of the sequence concurrently, all at once; exceptions are aggregated into
	/// <see cref="AggregateException"/>. Suitable only for small or known-bounded sequences.
	/// </summary>
	public static Task ForEachAsync<T>(this IEnumerable<T> sequence, Func<T, Task> action)
	{
		return Task.WhenAll(sequence.Select(action));
	}

	/// <summary>
	/// Executes a synchronous <paramref name="action"/> over the sequence in parallel on the thread pool
	/// limited by <paramref name="maxDegreeOfParallelism"/>.
	/// </summary>
	/// <remarks>
	/// Use for CPU-bound or short, non-blocking work on bounded collections where parallelism must be capped
	/// (avoiding thread pool saturation from <see cref="Task.WhenAll(IEnumerable{Task})"/> with per-item <see cref="Task.Run(Action)"/>).
	/// Not intended for I/O-bound work — prefer the <see cref="Func{T, TResult}"/>-based overload.
	/// Exceptions thrown by <paramref name="action"/> are collected and rethrown as an <see cref="AggregateException"/>
	/// when the returned task is awaited.
	/// </remarks>
	public static Task ForEachAsync<T>(
		this IEnumerable<T> sequence,
		Action<T> action,
		int maxDegreeOfParallelism)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegreeOfParallelism);

		ParallelOptions options = new()
		{
			MaxDegreeOfParallelism = maxDegreeOfParallelism
		};

		return Parallel.ForEachAsync(sequence.AsNotNull(), options, (item, _) =>
		{
			action(item);

			return ValueTask.CompletedTask;
		});
	}

	/// <summary>
	/// Performs the specified action on each element of a sequence, providing both the element and its index.
	/// </summary>
	public static void ForEachWithIndex<T>(this IEnumerable<T> sequence, Action<T, int> action)
	{
		T[] array = [.. sequence.AsNotNull()];

		for (int i = 0; i < array.Length; i++)
		{
			action(array[i], i);
		}
	}

	/// <summary>
	/// Converts a sequence to a delimited string.
	/// </summary>
	public static string JoinAsString<T>(this IEnumerable<T> sequence, string separator)
	{
		using Utf16ValueStringBuilder builder = ZString.CreateStringBuilder();

		foreach (T item in sequence.AsNotNull())
		{
			if (builder.Length != 0)
			{
				builder.Append(separator);
			}

			builder.Append(item);
		}

		return builder.ToString();
	}

	/// <summary>
	/// Orders the source sequence by the properties of another.
	/// </summary>
	/// <typeparam name="T">Type of the original sequence.</typeparam>
	/// <typeparam name="TOrdered">Type of ordered sequence.</typeparam>
	/// <param name="source">Original sequence.</param>
	/// <param name="ordered">Ordered sequence.</param>
	/// <param name="keySelector">Key selector.</param>
	/// <returns>An ordered sequence in which elements from the original are present and were not found in the other.</returns>
	public static IEnumerable<T> OrderBySequenceKeepSource<T, TOrdered>(
		this IEnumerable<T> source,
		IEnumerable<TOrdered> ordered,
		Func<T, TOrdered> keySelector)
	{
		T[] items = [.. source];

		ILookup<TOrdered, T> lookup = items.ToLookup(keySelector, x => x);

		HashSet<TOrdered> included = [];

		foreach (TOrdered orderedItem in ordered)
		{
			// Stryker disable once Block,Statement : the lookup gives no items for a key it lacks either
			if (!lookup.Contains(orderedItem))
			{
				continue;
			}

			foreach (T lookupItem in lookup[orderedItem])
			{
				yield return lookupItem;

				included.Add(orderedItem);
			}
		}

		foreach (T item in items)
		{
			if (!included.Contains(keySelector(item)))
			{
				yield return item;
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Checks a sequence for null, if the condition is true, returns an empty sequence.
	/// </summary>
	private static IEnumerable<T> AsNotNull<T>(this IEnumerable<T>? sequence) => sequence ?? [];
	#endregion
}
