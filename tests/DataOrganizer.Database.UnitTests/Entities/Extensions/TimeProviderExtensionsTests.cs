using AwesomeAssertions;
using DataOrganizer.Database.Entities.Extensions;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using System;

namespace DataOrganizer.Database.UnitTests.Entities.Extensions;

/// <summary>
/// Tests of <see cref="TimeProviderExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class TimeProviderExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="TimeProviderExtensions.GetEntityTimestamp" />: the moment is in UTC, not in the local time of the clock.
	/// </summary>
	[Test]
	public void GetEntityTimestamp_Gives_The_Current_Moment_In_Utc()
	{
		// Arrange
		FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

		time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

		// Act
		DateTime result = time.GetEntityTimestamp();

		// Assert
		result
			.Should()
			.Be(new DateTime(2026, 12, 10, 12, 0, 0))
			.And
			.BeIn(DateTimeKind.Utc);
	}
	#endregion
}
