namespace DataOrganizer.TestSupport.Guards.Dto;

/// <summary>
/// A file of the repository read as bytes: its path and its content.
/// </summary>
/// <param name="FilePath">Path of the file.</param>
/// <param name="Content">Bytes of the file.</param>
public sealed record BinaryFile(string FilePath, byte[] Content);
