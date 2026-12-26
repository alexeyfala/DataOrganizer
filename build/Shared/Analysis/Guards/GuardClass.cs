namespace DataOrganizer.Build;

/// <summary>
/// A class of guard tests with its descriptions, which are Markdown.
/// </summary>
internal sealed record GuardClass
{
	#region Properties
	/// <summary>
	/// Descriptions of its guard tests, in their order.
	/// </summary>
	public required IReadOnlyList<string> Checks { get; init; }

	/// <summary>
	/// Description of the class.
	/// </summary>
	public required string Description { get; init; }

	/// <summary>
	/// Name of the class.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Path of the file from the root of the repository, with a slash between folders.
	/// </summary>
	public required string Path { get; init; }

	/// <summary>
	/// Group of the class: its topic in the project of the guards, the name of the project elsewhere.
	/// </summary>
	public required string Topic { get; init; }
	#endregion
}
