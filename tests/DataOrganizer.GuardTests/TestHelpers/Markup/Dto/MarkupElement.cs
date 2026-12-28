using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// An element of a markup file with the path of its file.
/// </summary>
/// <param name="FilePath">Path of the file of the element.</param>
/// <param name="Element">Element of the markup.</param>
internal sealed record MarkupElement(string FilePath, XElement Element)
{
	#region Methods
	/// <summary>
	/// Describes the element for a failure: the file and the line of it, then its kind.
	/// </summary>
	public string Describe() => $"{Path.GetFileName(FilePath)}:{((IXmlLineInfo)Element).LineNumber} {Element.Name.LocalName}";
	#endregion
}
