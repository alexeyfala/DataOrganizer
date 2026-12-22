using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the reads of fields among the places that name them.
/// </summary>
internal static class FieldReadReader
{
	#region Methods
	/// <summary>
	/// Tells whether a place reads the field it names: every place but the target of <c>=</c>, an <c>out</c> argument and
	/// a <c>nameof</c>.
	/// </summary>
	public static bool IsRead(NamedReference<IFieldSymbol> reference)
	{
		return !NameofSyntax.IsInside(reference.Syntax)
			&& !WriteTargetReader.IsAssigned(reference.Syntax)
			&& !IsOutArgument(reference.Syntax);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a call writes a name through an <c>out</c> argument.
	/// </summary>
	private static bool IsOutArgument(SimpleNameSyntax name)
	{
		return name.FirstAncestorOrSelf<ArgumentSyntax>() is { } argument
			&& argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
			&& WriteTargetReader.EnumerateNames(argument.Expression).Contains(name);
	}
	#endregion
}
