using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the attributes of a type from its syntax.
/// </summary>
internal static class AttributeReader
{
	#region Methods
	/// <summary>
	/// Tells whether a type has one of the attributes, each named without its namespace and its <c>Attribute</c> suffix.
	/// </summary>
	public static bool HasAttribute(TypeDeclarationSyntax type, params string[] names)
	{
		return type
			.AttributeLists
			.SelectMany(static x => x.Attributes)
			.Any(x => names.Contains(GetName(x)));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gets the name of an attribute without its namespace and its <c>Attribute</c> suffix.
	/// </summary>
	private static string GetName(AttributeSyntax attribute)
	{
		string name = attribute.Name switch
		{
			QualifiedNameSyntax x => x.Right.Identifier.Text,
			SimpleNameSyntax x => x.Identifier.Text,
			_ => attribute.Name.ToString()
		};

		return name.EndsWith("Attribute", StringComparison.Ordinal) ? name[..^"Attribute".Length] : name;
	}
	#endregion
}
