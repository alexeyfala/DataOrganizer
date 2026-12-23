using DataOrganizer.Hierarchy.Dto;
using System;

namespace DataOrganizer.SystemIntegration.FileExecution.Dto;

/// <summary>
/// The file of the tree that runs in the operating system and the keeper of its key.
/// </summary>
internal abstract class ExecuteFileParametersBase
{
	#region Properties
	/// <inheritdoc cref="FileDto" />
	public required FileDto File { get; init; }

	/// <summary>
	/// Identifier of the password keeper holding the key of the file; <c>null</c> for plain contents.
	/// </summary>
	public Guid? KeeperId { get; init; }
	#endregion
}
