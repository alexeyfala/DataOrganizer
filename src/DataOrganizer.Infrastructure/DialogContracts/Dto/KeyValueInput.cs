namespace DataOrganizer.Infrastructure.DialogContracts.Dto;

/// <summary>
/// A key and an optional value entered by the user.
/// </summary>
public sealed record KeyValueInput
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the user confirmed by <see cref="KeyValueInputParameters.SecondaryConfirmText" />.
	/// </summary>
	public bool IsSecondaryConfirmed { get; init; }

	/// <summary>
	/// Entered key.
	/// </summary>
	public required string Key { get; init; }

	/// <summary>
	/// Entered value, if any.
	/// </summary>
	public string? Value { get; init; }
	#endregion
}
