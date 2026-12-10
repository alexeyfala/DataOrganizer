using DataOrganizer.Database.Entities.Models;
using System;

namespace DataOrganizer.Database.Entities.Extensions;

/// <summary>
/// Time the dates of the entities take from a <see cref="TimeProvider" />.
/// </summary>
public static class TimeProviderExtensions
{
	#region Methods
	/// <summary>
	/// Current moment for <see cref="ExplorerItemBase.CreatedAt" /> and <see cref="ExplorerItemBase.UpdatedAt" />, in UTC.
	/// </summary>
	public static DateTime GetEntityTimestamp(this TimeProvider timeProvider)
	{
		return timeProvider
			.GetUtcNow()
			.UtcDateTime;
	}
	#endregion
}
