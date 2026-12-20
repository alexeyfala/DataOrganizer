using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the names of the properties that a markup document writes: the sources its bindings may write back to and the
/// properties its attributes and property elements set.
/// </summary>
internal static partial class MarkupWriteReader
{
	#region Data
	/// <summary>
	/// Types of the bindings whose source is a property of the code; a template binding has a property of its control as
	/// its source.
	/// </summary>
	private static readonly string[] BindingNames = ["Binding", "CompiledBinding", "ReflectionBinding"];

	/// <summary>
	/// Modes of a binding that never write its source.
	/// </summary>
	private static readonly string?[] ReadingModes = ["OneTime", "OneWay"];
	#endregion

	#region Methods
	/// <summary>
	/// Enumerates the names of the properties the bindings of a document may write: the last name of the path of a
	/// binding whose mode is not one-way, a binding without a mode included, as the default mode of its target may write
	/// back.
	/// </summary>
	public static IEnumerable<string> EnumerateBoundNames(XDocument document)
	{
		return MarkupBindingReader
			.Read(document)
			.Where(static x => BindingNames.Contains(x.TypeName) && !ReadingModes.Contains(x.Mode))
			.Select(static x => x.Path is { } path ? IdentifierRegex().Matches(path).LastOrDefault()?.Value : null)
			.OfType<string>();
	}

	/// <summary>
	/// Enumerates the names of the properties the attributes and the property elements of a document set, without their
	/// owners; an attribute with a prefix sets a property only as an attached one, its owner before a dot.
	/// </summary>
	public static IEnumerable<string> EnumerateSetNames(XDocument document)
	{
		foreach (XElement element in document.Descendants())
		{
			if (IsQualified(element.Name.LocalName))
			{
				yield return GetPropertyName(element.Name.LocalName);
			}

			foreach (XAttribute attribute in element.Attributes())
			{
				if (!attribute.IsNamespaceDeclaration && (attribute.Name.Namespace == XNamespace.None || IsQualified(attribute.Name.LocalName)))
				{
					yield return GetPropertyName(attribute.Name.LocalName);
				}
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gets the name of a property without the owner that a qualified name puts before its last dot.
	/// </summary>
	private static string GetPropertyName(string name) => name[(name.LastIndexOf('.', StringComparison.Ordinal) + 1)..];

	/// <summary>
	/// Matches a name in the path of a binding.
	/// </summary>
	[GeneratedRegex(@"[A-Za-z_]\w*")]
	private static partial Regex IdentifierRegex();

	/// <summary>
	/// Tells whether a name is qualified by its owner, as <c>Owner.Property</c>.
	/// </summary>
	private static bool IsQualified(string name) => name.Contains('.', StringComparison.Ordinal);
	#endregion
}
