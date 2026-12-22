namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A project of the source folder of the repository.
/// </summary>
internal sealed record SourceProject
{
	#region Properties
	/// <summary>
	/// Start of the repository-relative paths of the files of the project: its folder with a closing slash.
	/// </summary>
	public required string Folder { get; init; }

	/// <summary>
	/// Whether the project builds a program; <see langword="false" /> for a library.
	/// </summary>
	public required bool IsProgram { get; init; }

	/// <summary>
	/// Name of the project, which is the name of its assembly.
	/// </summary>
	public required string Name { get; init; }
	#endregion
}
