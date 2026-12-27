using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the types of the application against having no use in it.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnusedTypeTests
{
	#region Methods
	/// <summary>
	/// Every type is used outside itself; the tests and the implementations of an interface do not count.
	/// </summary>
	[Test]
	public void Types_Are_Used()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation, RepositoryFiles.SourcePrefix)];

		// Act
		HashSet<INamedTypeSymbol> used =
		[
			with(SymbolEqualityComparer.Default),
			.. TypeReferenceReader
				.FindReferences(compilation, RepositoryFiles.SourcePrefix)
				.Concat(RepositoryFiles
					.EnumerateProjectMarkup()
					.SelectMany(x => MarkupTypeReader.FindReferences(compilation, x.Document)))
				.SelectMany(EnumerateUsed)
		];

		string[] unused =
		[
			.. types
				.Where(x => !used.Contains(x) && !OutsideCallers.IsCalled(x))
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		types
			.Should()
			.NotBeEmpty();

		unused
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the types a reference uses: the type it names and the types around that one, those that hold the
	/// reference itself left out.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateUsed(SourceTypeReference reference)
	{
		if (reference is { IsBase: true, Type.TypeKind: TypeKind.Interface })
		{
			yield break;
		}

		for (INamedTypeSymbol? type = reference.Type; type is not null; type = type.ContainingType)
		{
			if (!EnclosingTypeReader.IsInside(reference.Referrer, type))
			{
				yield return type.OriginalDefinition;
			}
		}
	}
	#endregion
}
