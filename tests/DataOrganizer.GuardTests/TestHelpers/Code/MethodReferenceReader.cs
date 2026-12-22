using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation where its code names methods: in a call, as a delegate or in a <c>nameof</c>, which needs
/// access to the method too; a documentation comment names none.
/// </summary>
internal static class MethodReferenceReader
{
	#region Methods
	/// <summary>
	/// Finds the places that name the methods of the given names; a place whose method the compilation cannot tell comes
	/// with its name only.
	/// </summary>
	public static IEnumerable<MethodReference> FindReferences(Compilation compilation, IReadOnlyCollection<string> names)
	{
		HashSet<string> wanted = [.. names];

		foreach (SyntaxTree tree in compilation.SyntaxTrees)
		{
			SimpleNameSyntax[] used =
			[
				.. tree
					.GetRoot()
					.DescendantNodes()
					.OfType<SimpleNameSyntax>()
					.Where(x => wanted.Contains(x.Identifier.ValueText))
			];

			if (used.Length == 0)
			{
				continue;
			}

			SemanticModel model = compilation.GetSemanticModel(tree);

			foreach (SimpleNameSyntax name in used)
			{
				foreach (IMethodSymbol? method in MemberNameBinder.FindMembers<IMethodSymbol>(model, name))
				{
					yield return new()
					{
						Method = method,
						Name = name.Identifier.ValueText,
						Referrer = EnclosingTypeReader.Find(model, name)
					};
				}
			}
		}
	}

	/// <summary>
	/// Tells whether a reference counts for a method: a reference to the method; a reference with its name only counts for
	/// every method of that name.
	/// </summary>
	public static bool Refers(MethodReference reference, IMethodSymbol method)
	{
		return reference.Method is { } named
			? SymbolEqualityComparer.Default.Equals(named, method.OriginalDefinition)
			: reference.Name == method.Name;
	}
	#endregion
}
