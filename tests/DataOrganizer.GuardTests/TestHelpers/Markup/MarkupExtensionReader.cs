using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the markup extensions of an element.
/// </summary>
internal static class MarkupExtensionReader
{
	#region Methods
	/// <summary>
	/// Enumerates the markup extensions in the attributes of an element, each followed by the ones nested in its arguments.
	/// </summary>
	public static IEnumerable<MarkupExtension> EnumerateExtensions(XElement element)
	{
		return element
			.Attributes()
			.Select(static x => MarkupExtensionParser.Parse(x.Value))
			.OfType<MarkupExtension>()
			.SelectMany(EnumerateWithNested);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates a markup extension and the ones nested in its arguments.
	/// </summary>
	private static IEnumerable<MarkupExtension> EnumerateWithNested(MarkupExtension extension)
	{
		return extension
			.Arguments
			.Select(static x => x.Extension)
			.OfType<MarkupExtension>()
			.SelectMany(EnumerateWithNested)
			.Prepend(extension);
	}
	#endregion
}
