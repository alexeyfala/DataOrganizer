using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.Documents.FileContents.Interfaces;

/// <summary>
/// Opens contents already read from the database, for a caller that needs them later than it can read them.
/// </summary>
internal interface IUnlockedContentsOpener
{
	#region Methods
	/// <summary>
	/// Opens the stored contents of a file without asking for a password; <c>null</c> when they stay closed. The contents of a
	/// file that is not encrypted are handed back as the same array.
	/// </summary>
	byte[]? OpenUnlocked(FileDto file, byte[] contents);
	#endregion
}
