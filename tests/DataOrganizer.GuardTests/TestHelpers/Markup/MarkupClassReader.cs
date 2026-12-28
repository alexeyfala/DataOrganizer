using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the style classes that markup gives an element.
/// </summary>
internal static class MarkupClassReader
{
	#region Data
	/// <summary>
	/// Attribute that sets the classes of an element.
	/// </summary>
	private const string ClassesAttributeName = "Classes";

	/// <summary>
	/// Start of the name of an attribute or a property element that sets one class, the class following it.
	/// </summary>
	private const string SingleClassPrefix = $"{ClassesAttributeName}.";
	#endregion

	#region Methods
	/// <summary>
	/// Reads the classes an element sets: the names in its <c>Classes</c> attribute and the class of an attribute or a
	/// property element that sets one class, the latter for a value an attribute cannot hold, as a multi-binding.
	/// </summary>
	public static IEnumerable<string> ReadClasses(XElement element)
	{
		IEnumerable<string> listed = element
			.Attributes(ClassesAttributeName)
			.SelectMany(static x => x.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));

		IEnumerable<string> single = element
			.Attributes()
			.Select(static x => x.Name.LocalName)
			.Concat(element.Elements().Select(static x => x.Name.LocalName))
			.Where(static x => x.StartsWith(SingleClassPrefix, StringComparison.Ordinal))
			.Select(static x => x[SingleClassPrefix.Length..]);

		return listed.Concat(single);
	}
	#endregion
}
