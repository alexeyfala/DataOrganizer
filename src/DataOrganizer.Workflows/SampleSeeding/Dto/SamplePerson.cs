using System;

namespace DataOrganizer.Workflows.SampleSeeding.Dto;

/// <summary>
/// Made-up person of the tables of the sample documents.
/// </summary>
internal sealed record SamplePerson
{
	#region Properties
	/// <summary>
	/// Day of birth.
	/// </summary>
	public required DateTime Birthday { get; init; }

	/// <summary>
	/// City the person lives in.
	/// </summary>
	public required string City { get; init; }

	/// <summary>
	/// Company the person works for.
	/// </summary>
	public required string Company { get; init; }

	/// <summary>
	/// Email address.
	/// </summary>
	public required string Email { get; init; }

	/// <summary>
	/// First name and last name.
	/// </summary>
	public required string Name { get; init; }
	#endregion
}
