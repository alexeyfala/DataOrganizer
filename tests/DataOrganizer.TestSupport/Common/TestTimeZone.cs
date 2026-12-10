using System;

namespace DataOrganizer.TestSupport.Common;

/// <summary>
/// Local time zone of the fake clocks, so that a local time never passes for UTC.
/// </summary>
public static class TestTimeZone
{
	#region Properties
	/// <summary>
	/// Zone nine hours ahead of UTC all year round.
	/// </summary>
	public static TimeZoneInfo AheadOfUtc { get; } = TimeZoneInfo.CreateCustomTimeZone(
		"UTC+09 test",
		TimeSpan.FromHours(9.0),
		"UTC+09 test",
		"UTC+09 test");
	#endregion
}
