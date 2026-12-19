namespace DataOrganizer.TestSupport.Guards.Dto;

/// <summary>
/// A text file of the repository: its path and its text.
/// </summary>
/// <param name="FilePath">Path of the file.</param>
/// <param name="Text">Text of the file.</param>
public sealed record TextFile(string FilePath, string Text);
