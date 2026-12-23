using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the regions that lay out the members of a type.
/// </summary>
internal static class RegionReader
{
	#region Methods
	/// <summary>
	/// Finds the innermost region that holds a member of a type, or <c>null</c> when no region of that type does.
	/// </summary>
	public static RegionDirectiveTriviaSyntax? FindRegion(MemberDeclarationSyntax member)
	{
		Stack<RegionDirectiveTriviaSyntax> regions = new();

		IEnumerable<SyntaxTrivia> trivia = ((TypeDeclarationSyntax)member.Parent!)
			.Members
			.TakeWhile(x => x.SpanStart <= member.SpanStart)
			.SelectMany(static x => x.GetLeadingTrivia());

		foreach (SyntaxTrivia directive in trivia)
		{
			if (directive.GetStructure() is RegionDirectiveTriviaSyntax region)
			{
				regions.Push(region);
			}
			else if (directive.IsKind(SyntaxKind.EndRegionDirectiveTrivia))
			{
				regions.TryPop(out _);
			}
		}

		return regions.TryPeek(out RegionDirectiveTriviaSyntax? innermost) ? innermost : null;
	}

	/// <summary>
	/// Gets the name of a region without the spaces around it.
	/// </summary>
	public static string GetName(RegionDirectiveTriviaSyntax region)
	{
		return region
			.EndOfDirectiveToken
			.ToFullString()
			.Trim();
	}
	#endregion
}
