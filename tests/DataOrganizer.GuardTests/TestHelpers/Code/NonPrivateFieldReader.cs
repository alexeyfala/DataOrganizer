using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Finds the fields and constants that are not private, those left out whose presence or access something outside the
/// code that names them decides.
/// </summary>
internal static class NonPrivateFieldReader
{
	#region Data
	/// <summary>
	/// Attribute of a type whose fields the layout of its memory holds, read or not.
	/// </summary>
	private const string StructLayoutName = "System.Runtime.InteropServices.StructLayoutAttribute";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the fields and constants of the types declared in the files under the path, every file by default: no member
	/// of an enum, no field of a type with <c>[StructLayout]</c>, no field that registers a property of Avalonia.
	/// </summary>
	public static IEnumerable<IFieldSymbol> FindFields(Compilation compilation, string pathPrefix = "")
	{
		HashSet<IFieldSymbol> registrations =
		[
			with(SymbolEqualityComparer.Default),
			.. AvaloniaPropertyReader
				.FindProperties(compilation, pathPrefix)
				.Select(static x => x.Field)
		];

		return DeclaredTypeReader
			.FindTypes(compilation, pathPrefix)
			.Where(static x => x.TypeKind != TypeKind.Enum && !HasLayout(x))
			.SelectMany(static x => x.GetMembers().OfType<IFieldSymbol>())
			.Where(x => x.DeclaredAccessibility != Accessibility.Private && !registrations.Contains(x));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a type sets the layout of its memory.
	/// </summary>
	private static bool HasLayout(INamedTypeSymbol type)
	{
		return type
			.GetAttributes()
			.Any(static x => x.AttributeClass?.ToDisplayString() == StructLayoutName);
	}
	#endregion
}
