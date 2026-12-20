using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// An element of a markup file with the path of its file.
/// </summary>
/// <param name="FilePath">Path of the file of the element.</param>
/// <param name="Element">Element of the markup.</param>
internal sealed record MarkupElement(string FilePath, XElement Element);
