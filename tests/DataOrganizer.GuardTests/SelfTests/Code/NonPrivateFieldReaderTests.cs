using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="NonPrivateFieldReader" /> type.
/// </summary>
[TestFixture]
internal sealed class NonPrivateFieldReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="NonPrivateFieldReader.FindFields" />: fields and constants of every access but private are found, those of
	/// a struct without a layout too.
	/// </summary>
	[Test]
	public void FindFields_Finds_The_Fields_And_Constants_That_Are_Not_Private()
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(
			"""
			class C
			{
				public const int A = 1;

				internal static readonly int B = 1;

				protected readonly int D = 1;
			}

			struct S { public int E; }
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		// Act
		IFieldSymbol[] fields = [.. NonPrivateFieldReader.FindFields(compilation)];

		// Assert
		fields.Select(static x => x.Name)
			.Should()
			.Equal("A", "B", "D", "E");
	}

	/// <summary>
	/// <see cref="NonPrivateFieldReader.FindFields" />: a private field and a field that something outside the code holds
	/// are left out.
	/// </summary>
	[TestCaseSource(nameof(NoFieldSamples))]
	public void FindFields_Leaves_Out_Private_Fields_And_Fields_Held_From_Outside(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		IFieldSymbol[] fields = [.. NonPrivateFieldReader.FindFields(compilation)];

		// Assert
		fields
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="NonPrivateFieldReader.FindFields" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindFields_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse("class C { public int F; }");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample, filePath: filePath);

		// Act
		IFieldSymbol[] fields = [.. NonPrivateFieldReader.FindFields(compilation, "src/")];

		// Assert
		fields
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples without a field to find.
	/// </summary>
	private static IEnumerable<TestCaseData> NoFieldSamples()
	{
		yield return new TestCaseData("class C { private const int F = 1; }")
			.SetName("{m}(private constant)");

		yield return new TestCaseData("enum C { F }")
			.SetName("{m}(member of an enum)");

		yield return new TestCaseData(
			"""
			using System.Runtime.InteropServices;

			[StructLayout(LayoutKind.Sequential)]
			struct C { public int F; }
			""")
			.SetName("{m}(field of a type with a layout)");

		yield return new TestCaseData(
			"""
			namespace Avalonia { public class AvaloniaProperty { } }

			class C { public static readonly Avalonia.AvaloniaProperty FProperty = new(); }
			""")
			.SetName("{m}(property of Avalonia)");
	}
	#endregion
}
