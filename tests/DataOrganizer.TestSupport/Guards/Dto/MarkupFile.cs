using System.Xml.Linq;

namespace DataOrganizer.TestSupport.Guards.Dto;

/// <summary>
/// A markup file of the repository: its path and its parsed document.
/// </summary>
/// <param name="FilePath">Path of the file.</param>
/// <param name="Document">Document parsed from the file.</param>
public sealed record MarkupFile(string FilePath, XDocument Document);
