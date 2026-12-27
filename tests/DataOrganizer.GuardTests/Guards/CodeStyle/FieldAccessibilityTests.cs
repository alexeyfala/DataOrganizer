using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the fields and constants of the application against an access wider than their readers need; a field the tests
/// name stays open to them.
/// </summary>
[Guard]
[TestFixture]
internal sealed class FieldAccessibilityTests
{
	#region Methods
	/// <summary>
	/// A field or a constant of the application that its own type reads, and that nothing outside its type names (the code
	/// of the application or of the tests, the markup), is private.
	/// </summary>
	[Test]
	public void Fields_Read_Only_By_Their_Type_Are_Private()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IFieldSymbol[] fields = [.. NonPrivateFieldReader.FindFields(compilation, RepositoryFiles.SourcePrefix)];

		HashSet<MarkupStaticMember> readInMarkup = MarkupStaticReader.ReadProjectMembers();

		// Act
		ILookup<string, NamedReference<IFieldSymbol>> references = NamedReferenceReader
			.FindReferences<IFieldSymbol>(compilation, [.. fields.Select(static x => x.Name)])
			.ToLookup(static x => x.Name);

		string[] wide =
		[
			.. fields
				.Where(x => !readInMarkup.Contains(new(x.ContainingType.Name, x.Name)) && IsReadOnlyInside(x, references[x.Name]))
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		fields
			.Should()
			.NotBeEmpty();

		wide
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether the type of a field reads it, and no code outside the type names it.
	/// </summary>
	private static bool IsReadOnlyInside(IFieldSymbol field, IEnumerable<NamedReference<IFieldSymbol>> references)
	{
		NamedReference<IFieldSymbol>[] own = [.. references.Where(x => NamedReferenceReader.Refers(x, field))];

		return own.Any(FieldReadReader.IsRead) && own.All(x => EnclosingTypeReader.IsInside(x.Referrer, field.ContainingType));
	}
	#endregion
}
