using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the members that the parameter list of a type declares: its primary constructor and the positional properties
/// of a record, which take no access modifier.
/// </summary>
internal static class PrimaryConstructorMembers
{
	#region Methods
	/// <summary>
	/// Tells whether the parameter list of its type declares a member.
	/// </summary>
	public static bool IsDeclaredByParameters(ISymbol member)
	{
		return member.DeclaringSyntaxReferences.Any(static x => x.GetSyntax() is ParameterSyntax or TypeDeclarationSyntax);
	}
	#endregion
}
