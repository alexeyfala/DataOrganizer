namespace DataOrganizer.Build;

/// <summary>
/// A place of a finding, with the names its message differs in from the others of its kind.
/// </summary>
internal sealed record Place
{
	#region Properties
	/// <summary>
	/// Place of the finding, as <see cref="Finding.File" /> gives it.
	/// </summary>
	public required string File { get; init; }

	/// <summary>
	/// Line of the place, 0 when there is none.
	/// </summary>
	public required int Line { get; init; }

	/// <summary>
	/// Names of the message that the message of the kind hides, in their order.
	/// </summary>
	public required IReadOnlyList<string> Names { get; init; }
	#endregion
}
