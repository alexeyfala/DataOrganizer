using DataOrganizer.Shared.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace DataOrganizer.TestSupport.Common;

/// <summary>
/// Factory methods that build random primitive values.
/// </summary>
public static class RandomValues
{
	#region Methods
	/// <summary>
	/// Generates a random sequence of bytes.
	/// </summary>
	public static byte[] CreateBytes(int length) => RandomNumberGenerator.GetBytes(length);

	/// <summary>
	/// Generates a random directory name.
	/// </summary>
	public static string CreateDirectoryName() => $"{RandomString.Create(6)}_directory";

	/// <summary>
	/// Generates a random <see cref="double" /> number within a given range.
	/// </summary>
	/// <remarks>
	/// <see href="https://code-maze.com/csharp-random-double-range" />.
	/// </remarks>
	public static double CreateDouble(double minValue, double maxValue)
	{
		double fraction = RandomNumberGenerator.GetInt32(int.MaxValue) / (double)int.MaxValue;

		return minValue + (fraction * (maxValue - minValue));
	}

	/// <summary>
	/// Generates a random <see cref="Enum" /> value.
	/// </summary>
	public static T CreateEnumValue<T>() where T : struct, Enum
	{
		T[] values = Enum.GetValues<T>();

		int index = RandomNumberGenerator.GetInt32(values.Length);

		return (T)values.GetValue(index)!;
	}

	/// <summary>
	/// Returns a random enum value other than <paramref name="excluded" />.
	/// </summary>
	public static T CreateEnumValueExcept<T>(T excluded) where T : Enum
	{
		T[] remaining = [.. Enum
			.GetValues(typeof(T))
			.Cast<T>()
			.Where(value => !EqualityComparer<T>.Default.Equals(value, excluded))];

		if (remaining.IsEmpty())
		{
			throw new InvalidOperationException("No enum values available to select after exclusion.");
		}

		int index = RandomNumberGenerator.GetInt32(remaining.Length);

		return remaining[index];
	}

	/// <summary>
	/// Generates a random file name with the given extension.
	/// </summary>
	public static string CreateFileName(int length, string extension)
	{
		return $"{RandomString.Create(length)}_file{extension}";
	}

	/// <summary>
	/// Generates a random file name with a random extension.
	/// </summary>
	public static string CreateFileName(int length)
	{
		return $"{RandomString.Create(length)}_file.{RandomString.Create(3).ToLowerInvariant()}";
	}

	/// <summary>
	/// Creates the required number of random <see cref="Guid" /> objects.
	/// </summary>
	public static IEnumerable<Guid> CreateGuids(int count)
	{
		for (int i = 0; i < count; i++)
		{
			yield return Guid.NewGuid();
		}
	}

	/// <summary>
	/// Generates a random <see cref="int" /> number within a given range.
	/// </summary>
	public static int CreateInt(int minValue, int maxValue) => RandomNumberGenerator.GetInt32(minValue, maxValue);

	/// <summary>
	/// Generates a random number between 10 and 100.
	/// </summary>
	public static int CreateIntFrom10To100() => CreateInt(10, 101);

	/// <summary>
	/// Generates a random moment in UTC from 2000 to 2030, in whole seconds as the database keeps dates.
	/// </summary>
	public static DateTime CreateUtcDateTime()
	{
		DateTime first = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

		DateTime last = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

		return first.AddSeconds(RandomNumberGenerator.GetInt32((int)(last - first).TotalSeconds));
	}

	/// <summary>
	/// Generates a random moment from one second to a year after <paramref name="moment" />, in whole seconds.
	/// </summary>
	public static DateTime CreateUtcDateTimeAfter(DateTime moment)
	{
		return moment.AddSeconds(RandomNumberGenerator.GetInt32(1, (int)TimeSpan.FromDays(365.0).TotalSeconds));
	}
	#endregion
}
