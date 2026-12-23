using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;

namespace DataOrganizer.Infrastructure.AppUpdates.Helpers;

/// <summary>
/// The primary rate limit of the GitHub API, as a response reports it.
/// </summary>
internal static class GitHubRateLimit
{
	#region Data
	/// <summary>
	/// Header with the number of requests left in the current window.
	/// </summary>
	private const string RemainingHeader = "x-ratelimit-remaining";

	/// <summary>
	/// Header with the end of the current window, in UTC epoch seconds.
	/// </summary>
	private const string ResetHeader = "x-ratelimit-reset";
	#endregion

	#region Methods
	/// <summary>
	/// <c>True</c> when the response refuses a request because no requests are left; <paramref name="reset" /> is when
	/// the limit renews.
	/// </summary>
	public static bool TryGetReset(HttpResponseMessage response, out DateTimeOffset reset)
	{
		reset = default;

		if (response.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
			|| ReadHeader(response, RemainingHeader) != "0"
			|| !long.TryParse(
				ReadHeader(response, ResetHeader),
				NumberStyles.None,
				CultureInfo.InvariantCulture,
				out long seconds))
		{
			return false;
		}

		reset = DateTimeOffset.FromUnixTimeSeconds(seconds);

		return true;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// The first value of a response header, or <see langword="null" /> when the response has none.
	/// </summary>
	private static string? ReadHeader(HttpResponseMessage response, string name)
	{
		return response.Headers.TryGetValues(name, out IEnumerable<string>? values)
			? values.FirstOrDefault()
			: null;
	}
	#endregion
}
