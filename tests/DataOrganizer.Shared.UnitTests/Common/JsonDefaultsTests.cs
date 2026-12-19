using AwesomeAssertions;
using DataOrganizer.Shared.Common;
using System;
using System.Text.Json;

namespace DataOrganizer.Shared.UnitTests.Common;

/// <summary>
/// Tests of <see cref="JsonDefaults" /> type.
/// </summary>
[TestFixture]
internal sealed class JsonDefaultsTests
{
	#region Methods
	/// <summary>
	/// <see cref="JsonDefaults.StrictReadOptions" />: a number that names a member of an enum reads as that member, in a
	/// nullable enum too.
	/// </summary>
	[Test]
	public void StrictReadOptions_Reads_The_Members_Of_An_Enum()
	{
		// Act
		StrictReadSample? result = JsonSerializer.Deserialize<StrictReadSample>(
			"""{ "Day": 3, "Name": "name", "OptionalDay": 5 }""",
			JsonDefaults.StrictReadOptions);

		// Assert
		result!.Day
			.Should()
			.Be(DayOfWeek.Wednesday);

		result.OptionalDay
			.Should()
			.Be(DayOfWeek.Friday);
	}

	/// <summary>
	/// <see cref="JsonDefaults.StrictReadOptions" />: a <c>null</c> in a non-nullable property fails the reading.
	/// </summary>
	[Test]
	public void StrictReadOptions_Refuses_A_Null_In_A_Non_Nullable_Property()
	{
		// Act
		Action act = () => JsonSerializer.Deserialize<StrictReadSample>(
			"""{ "Day": 3, "Name": null }""",
			JsonDefaults.StrictReadOptions);

		// Assert
		act
			.Should()
			.Throw<JsonException>();
	}

	/// <summary>
	/// <see cref="JsonDefaults.StrictReadOptions" />: a number that names no member of an enum fails the reading, in a
	/// nullable enum too.
	/// </summary>
	[TestCase("""{ "Day": 7, "Name": "name" }""")]
	[TestCase("""{ "Day": -1, "Name": "name" }""")]
	[TestCase("""{ "Day": 3, "Name": "name", "OptionalDay": 9 }""")]
	public void StrictReadOptions_Refuses_A_Number_Outside_An_Enum(string json)
	{
		// Act
		Action act = () => JsonSerializer.Deserialize<StrictReadSample>(json, JsonDefaults.StrictReadOptions);

		// Assert
		act
			.Should()
			.Throw<JsonException>();
	}
	#endregion
}

/// <summary>
/// Sample value read with the strict options.
/// </summary>
internal sealed class StrictReadSample
{
	/// <summary>
	/// Day that has to name a member of its enum.
	/// </summary>
	public DayOfWeek Day { get; init; }

	/// <summary>
	/// Name that cannot be <c>null</c>.
	/// </summary>
	public string Name { get; init; } = string.Empty;

	/// <summary>
	/// Day that may be missing.
	/// </summary>
	public DayOfWeek? OptionalDay { get; init; }
}
