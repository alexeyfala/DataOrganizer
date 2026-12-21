using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="DeclaredTypeReader" /> type.
/// </summary>
[TestFixture]
internal sealed class DeclaredTypeReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="DeclaredTypeReader.FindTypes" />: every kind of type is found, a nested one and a delegate too and a
	/// partial one once.
	/// </summary>
	[Test]
	public void FindTypes_Finds_Nested_Types_Delegates_And_A_Partial_One_Once()
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(
			"""
			partial class C { class D { } }

			partial class C { }

			struct E { }

			enum F { }

			delegate void G();
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		// Act
		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		// Assert
		types.Select(static x => x.Name)
			.Should()
			.Equal("C", "D", "E", "F", "G");
	}

	/// <summary>
	/// <see cref="DeclaredTypeReader.FindTypes" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindTypes_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse("class C { }"), filePath: filePath);

		// Act
		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation, "src/")];

		// Assert
		types
			.Should()
			.HaveCount(count);
	}
	#endregion
}
