using AwesomeAssertions;
using DataOrganizer.Infrastructure.AppUpdates.Helpers;
using System;
using System.Net;
using System.Net.Http;

namespace DataOrganizer.Infrastructure.UnitTests.AppUpdates.Helpers;

/// <summary>
/// Tests of <see cref="GitHubRateLimit" /> type.
/// </summary>
[TestFixture]
internal sealed class GitHubRateLimitTests
{
	#region Methods
	/// <summary>
	/// <see cref="GitHubRateLimit.TryGetReset" />: a refusal with no requests left gives the moment the limit renews.
	/// </summary>
	[TestCase(HttpStatusCode.Forbidden)]
	[TestCase(HttpStatusCode.TooManyRequests)]
	public void TryGetReset_Reads_The_Reset_Of_An_Exhausted_Limit(HttpStatusCode status)
	{
		// Arrange
		using HttpResponseMessage response = CreateResponse(status, "0", "1700000000");

		// Act
		bool result = GitHubRateLimit.TryGetReset(response, out DateTimeOffset reset);

		// Assert
		result
			.Should()
			.BeTrue();

		reset
			.Should()
			.Be(new DateTimeOffset(2023, 11, 14, 22, 13, 20, TimeSpan.Zero));
	}

	/// <summary>
	/// <see cref="GitHubRateLimit.TryGetReset" />: a response that does not refuse over a spent limit is not one.
	/// </summary>
	[TestCase(HttpStatusCode.OK, "0", "1700000000")]
	[TestCase(HttpStatusCode.Forbidden, "1", "1700000000")]
	[TestCase(HttpStatusCode.Forbidden, null, "1700000000")]
	[TestCase(HttpStatusCode.Forbidden, "0", null)]
	[TestCase(HttpStatusCode.Forbidden, "0", "soon")]
	public void TryGetReset_Rejects_A_Response_Without_A_Spent_Limit(
		HttpStatusCode status,
		string? remaining,
		string? resetSeconds)
	{
		// Arrange
		using HttpResponseMessage response = CreateResponse(status, remaining, resetSeconds);

		// Act
		bool result = GitHubRateLimit.TryGetReset(response, out _);

		// Assert
		result
			.Should()
			.BeFalse();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a response with the given status and, where given, the rate limit headers of GitHub.
	/// </summary>
	private static HttpResponseMessage CreateResponse(
		HttpStatusCode status,
		string? remaining,
		string? resetSeconds)
	{
		HttpResponseMessage response = new(status);

		if (remaining is not null)
		{
			response.Headers.Add("x-ratelimit-remaining", remaining);
		}

		if (resetSeconds is not null)
		{
			response.Headers.Add("x-ratelimit-reset", resetSeconds);
		}

		return response;
	}
	#endregion
}
