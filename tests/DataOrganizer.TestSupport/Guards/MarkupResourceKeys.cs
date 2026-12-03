using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DataOrganizer.TestSupport.Guards;

/// <summary>
/// The resource keys a markup file declares and the ones it references.
/// </summary>
public static partial class MarkupResourceKeys
{
	#region Data
	/// <summary>
	/// Attribute naming a resource in the element form of a reference.
	/// </summary>
	private const string ResourceKeyAttributeName = "ResourceKey";

	/// <summary>
	/// Name of the <c>x:Key</c> attribute that declares a resource.
	/// </summary>
	private static readonly XName KeyAttributeName = XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key";
	#endregion

	#region Methods
	/// <summary>
	/// Reads the attributes of a markup file that declare a resource key.
	/// </summary>
	public static IEnumerable<XAttribute> ReadDeclared(XDocument document)
	{
		return document
			.Descendants()
			.Select(static x => x.Attribute(KeyAttributeName))
			.OfType<XAttribute>();
	}

	/// <summary>
	/// Reads the resource keys a markup file references through a StaticResource or DynamicResource extension or through
	/// the element form of a reference.
	/// </summary>
	public static IEnumerable<string> ReadReferenced(XDocument document)
	{
		foreach (XElement element in document.Descendants())
		{
			if (element.Attribute(ResourceKeyAttributeName) is { } resourceKey)
			{
				yield return resourceKey.Value;
			}

			foreach (XAttribute attribute in element.Attributes())
			{
				foreach (Match match in ReferenceRegex().Matches(attribute.Value))
				{
					yield return match.Groups["key"].Value;
				}
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a StaticResource or DynamicResource reference and captures the key.
	/// </summary>
	[GeneratedRegex(@"\{(?:Static|Dynamic)Resource\s+(?<key>[^}\s]+)\s*\}")]
	private static partial Regex ReferenceRegex();
	#endregion
}
