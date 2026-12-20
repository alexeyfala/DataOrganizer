using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells where code only names a member through <c>nameof</c>.
/// </summary>
internal static class NameofSyntax
{
	#region Data
	/// <summary>
	/// Name of the operator that only names a member.
	/// </summary>
	private const string NameofName = "nameof";
	#endregion

	#region Methods
	/// <summary>
	/// Tells whether a name stands inside a <c>nameof</c>, which only names it.
	/// </summary>
	public static bool IsInside(SimpleNameSyntax name)
	{
		return name
			.Ancestors()
			.OfType<InvocationExpressionSyntax>()
			.Any(static x => x.Expression is IdentifierNameSyntax { Identifier.ValueText: NameofName });
	}
	#endregion
}
