using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation where its code names members of one kind, a <c>nameof</c> included, which needs access to
/// the member too; a documentation comment names none.
/// </summary>
internal static class NamedReferenceReader
{
	#region Methods
	/// <summary>
	/// Finds the places that name the members of the given names in the files whose path starts with
	/// <paramref name="pathPrefix" />, every file by default; a place whose member the compilation cannot tell comes with
	/// its name only.
	/// </summary>
	public static IEnumerable<NamedReference<TSymbol>> FindReferences<TSymbol>(
		Compilation compilation,
		IReadOnlyCollection<string> names,
		string pathPrefix = "") where TSymbol : class, ISymbol
	{
		HashSet<string> wanted = [.. names];

		foreach (SyntaxTree tree in compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal)))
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
				foreach (TSymbol? member in MemberNameBinder.FindMembers<TSymbol>(model, name))
				{
					yield return new()
					{
						Member = member,
						Referrer = EnclosingTypeReader.Find(model, name),
						Syntax = name
					};
				}
			}
		}
	}

	/// <summary>
	/// Tells whether a reference counts for a member: a reference to the member; a reference with its name only counts for
	/// every member of that name.
	/// </summary>
	public static bool Refers<TSymbol>(NamedReference<TSymbol> reference, TSymbol member) where TSymbol : class, ISymbol
	{
		return reference.Member is { } named
			? SymbolEqualityComparer.Default.Equals(named, member.OriginalDefinition)
			: reference.Name == member.Name;
	}
	#endregion
}
