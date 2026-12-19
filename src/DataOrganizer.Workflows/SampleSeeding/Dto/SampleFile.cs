using DataOrganizer.Database.Entities.Enums;

namespace DataOrganizer.Workflows.SampleSeeding.Dto;

/// <summary>
/// File or dataset of the samples whose contents are a text, with the path of its folder.
/// </summary>
internal sealed record SampleFile
{
	#region Properties
	/// <summary>
	/// Path of the folder under the folder of the run, its names split by <c>/</c>.
	/// </summary>
	public required string Folder { get; init; }

	/// <summary>
	/// Kind of the object: a file or a dataset.
	/// </summary>
	public required EntityKind Kind { get; init; }

	/// <summary>
	/// Name of the object in its folder.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Contents of the object.
	/// </summary>
	public required string Text { get; init; }
	#endregion
}
