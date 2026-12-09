using System;
using System.Net.Http;

namespace DataOrganizer.Infrastructure.UnitTests.AppUpdates.TestHelpers.Fakes;

/// <summary>
/// Data of a request received by <see cref="StubHttpMessageHandler" />.
/// </summary>
internal sealed class StubHttpRequest
{
	#region Properties
	/// <summary>
	/// Body of the request.
	/// </summary>
	public required string? Content { get; init; }

	/// <summary>
	/// Method of the request.
	/// </summary>
	public required HttpMethod Method { get; init; }

	/// <summary>
	/// Address of the request.
	/// </summary>
	public required Uri? Uri { get; init; }
	#endregion
}
