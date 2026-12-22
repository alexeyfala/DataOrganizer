using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the types of the code that a markup document names: in elements, in attached properties and in values.
/// </summary>
internal static partial class MarkupTypeReader
{
	#region Methods
	/// <summary>
	/// Finds the places that name types the compilation declares; the type the document builds, its <c>x:Class</c>, is the
	/// one that names them.
	/// </summary>
	public static IEnumerable<SourceTypeReference> FindReferences(Compilation compilation, XDocument document)
	{
		INamedTypeSymbol? referrer = document.Root?.Attribute(XamlNames.Class) is { } name
			? compilation.Assembly.GetTypeByMetadataName(name.Value)
			: null;

		return document
			.Descendants()
			.SelectMany(x => EnumerateTypes(compilation, x))
			.OfType<INamedTypeSymbol>()
			.Select(x => new SourceTypeReference
			{
				IsBase = false,
				Referrer = referrer,
				Type = x
			});
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the types that an element, its attributes and its text name; <see langword="null" /> for a name of no
	/// type of the compilation.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol?> EnumerateTypes(Compilation compilation, XElement element)
	{
		// A name with a dot is a property after its owner.
		IEnumerable<INamedTypeSymbol?> named = element
			.Attributes()
			.Select(static x => x.Name)
			.Prepend(element.Name)
			.Select(x => MarkupTypeBinder.FindType(compilation, x.Namespace, x.LocalName.Split('.')[0]));

		IEnumerable<INamedTypeSymbol?> written = element
			.Attributes()
			.Select(static x => x.Value)
			.Concat(element.Nodes().OfType<XText>().Select(static x => x.Value))
			.SelectMany(static x => PrefixedNameRegex().Matches(x))
			.Select(x => MarkupTypeBinder.FindType(
				compilation,
				element.GetNamespaceOfPrefix(x.Groups["prefix"].Value),
				x.Groups["name"].Value));

		return named.Concat(written);
	}

	/// <summary>
	/// Matches a name with its prefix in a value: after a colon, or after a bar in a style selector.
	/// </summary>
	[GeneratedRegex(@"(?<![\w.:-])(?<prefix>[A-Za-z_][\w-]*)[:|](?<name>[A-Za-z_]\w*)")]
	private static partial Regex PrefixedNameRegex();
	#endregion
}
