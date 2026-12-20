using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Finds the properties that a name in the code refers to.
/// </summary>
internal static class PropertyNameBinder
{
	#region Methods
	/// <summary>
	/// Finds the properties a name refers to, as declared: the one it binds to, or the candidates when the binding fails;
	/// one unknown property, <see langword="null" />, when the compilation has no candidate, and none when it refers to
	/// no property.
	/// </summary>
	public static IEnumerable<IPropertySymbol?> FindProperties(SemanticModel model, SimpleNameSyntax name)
	{
		SymbolInfo info = model.GetSymbolInfo(name);

		if (info.Symbol is not null)
		{
			return info.Symbol is IPropertySymbol property ? [property.OriginalDefinition] : [];
		}

		if (info.CandidateSymbols.Length == 0)
		{
			return [null];
		}

		return info
			.CandidateSymbols
			.OfType<IPropertySymbol>()
			.Select(static x => x.OriginalDefinition);
	}
	#endregion
}
