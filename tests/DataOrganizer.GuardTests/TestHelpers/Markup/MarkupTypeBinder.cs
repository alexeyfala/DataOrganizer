using Microsoft.CodeAnalysis;
using System;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Finds the type of the code that a name in the markup stands for.
/// </summary>
internal static class MarkupTypeBinder
{
	#region Data
	/// <summary>
	/// End of the name of a markup extension, which the markup may leave out.
	/// </summary>
	private const string ExtensionSuffix = "Extension";

	/// <summary>
	/// Start of an XML namespace that stands for a namespace of the code.
	/// </summary>
	private const string UsingPrefix = "using:";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the type that a name with its prefix, such as <c>views:NoteView</c>, stands for in the scope of an element;
	/// <see langword="null" /> when the compilation declares none.
	/// </summary>
	public static INamedTypeSymbol? FindType(
		Compilation compilation,
		XElement scope,
		string name)
	{
		int colon = name.IndexOf(':', StringComparison.Ordinal);

		return colon > 0
			? FindType(compilation, scope.GetNamespaceOfPrefix(name[..colon]), name[(colon + 1)..])
			: null;
	}

	/// <summary>
	/// Finds the type of a name in an XML namespace; <see langword="null" /> when the compilation declares none.
	/// </summary>
	public static INamedTypeSymbol? FindType(
		Compilation compilation,
		XNamespace? space,
		string name)
	{
		if (space?.NamespaceName.StartsWith(UsingPrefix, StringComparison.Ordinal) != true)
		{
			return null;
		}

		string fullName = $"{space.NamespaceName[UsingPrefix.Length..]}.{name}";

		return compilation.Assembly.GetTypeByMetadataName(fullName)
			?? compilation.Assembly.GetTypeByMetadataName(fullName + ExtensionSuffix);
	}
	#endregion
}
