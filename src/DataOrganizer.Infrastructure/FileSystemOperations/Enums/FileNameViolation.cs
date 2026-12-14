using DataOrganizer.Infrastructure.FileSystemOperations.Helpers;

namespace DataOrganizer.Infrastructure.FileSystemOperations.Enums;

/// <summary>
/// The first rule of <see cref="FileNameRules" /> that a file name breaks.
/// </summary>
public enum FileNameViolation
{
	/// <summary>
	/// The name keeps every rule.
	/// </summary>
	None,

	/// <summary>
	/// The name is empty.
	/// </summary>
	Empty,

	/// <summary>
	/// The name holds a character that a file name cannot hold.
	/// </summary>
	ForbiddenChar,

	/// <summary>
	/// Windows takes the name for a device.
	/// </summary>
	ReservedName,

	/// <summary>
	/// The name ends with a dot or white space, which Windows drops.
	/// </summary>
	IgnoredTail,

	/// <summary>
	/// The name is longer than a file name may be.
	/// </summary>
	TooLong,

	/// <summary>
	/// The full path of the file is longer than every program of Windows opens.
	/// </summary>
	PathTooLong
}
