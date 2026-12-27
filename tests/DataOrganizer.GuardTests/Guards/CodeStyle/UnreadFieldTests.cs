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
/// Guards the fields and constants of the application that are not private against having no reader in its code or its
/// markup; the reads of the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnreadFieldTests
{
	#region Methods
	/// <summary>
	/// A field or a constant of the application that is not private is read by the code of the application or by
	/// <c>x:Static</c> in its markup.
	/// </summary>
	[Test]
	public void Fields_Are_Read()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IFieldSymbol[] fields = [.. NonPrivateFieldReader.FindFields(compilation, RepositoryFiles.SourcePrefix)];

		HashSet<MarkupStaticMember> readInMarkup = MarkupStaticReader.ReadProjectMembers();

		// Act
		ILookup<string, NamedReference<IFieldSymbol>> reads = NamedReferenceReader
			.FindReferences<IFieldSymbol>(compilation, [.. fields.Select(static x => x.Name)], RepositoryFiles.SourcePrefix)
			.Where(FieldReadReader.IsRead)
			.ToLookup(static x => x.Name);

		string[] unread =
		[
			.. fields
				.Where(x => !readInMarkup.Contains(new(x.ContainingType.Name, x.Name))
					&& !reads[x.Name].Any(read => NamedReferenceReader.Refers(read, x)))
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		fields
			.Should()
			.NotBeEmpty();

		unread
			.Should()
			.HaveCount(0);
	}
	#endregion
}
