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
/// Tests of <see cref="AvaloniaPropertyReader" /> type.
/// </summary>
[TestFixture]
internal sealed class AvaloniaPropertyReaderTests
{
	#region Data
	/// <summary>
	/// Types of Avalonia that the samples register their properties with.
	/// </summary>
	private const string AvaloniaTypes = """
		namespace Avalonia
		{
			public class AvaloniaProperty { }

			public sealed class StyledProperty<T> : AvaloniaProperty { }
		}

		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="AvaloniaPropertyReader.FindAccessors" />: the <c>Get</c> and <c>Set</c> methods of the attached
	/// properties are found, a property without one of them included; a method named after no property is none.
	/// </summary>
	[Test]
	public void FindAccessors_Finds_The_Get_And_Set_Methods_Of_The_Attached_Properties()
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(
			AvaloniaTypes
			+ """
			class C
			{
				public static readonly Avalonia.StyledProperty<int> SizeProperty = new();

				public static readonly Avalonia.StyledProperty<int> MarkProperty = new();

				public static readonly Avalonia.StyledProperty<int> NoteProperty = new();

				public int Size => 0;

				public static int GetMark(object target) => 0;

				public static void SetMark(object target, int value) { }

				public static void SetNote(object target, int value) { }

				public static int GetOther(object target) => 0;
			}
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		// Act
		IMethodSymbol[] accessors = [.. AvaloniaPropertyReader.FindAccessors(compilation)];

		// Assert
		accessors.Select(static x => x.Name)
			.Should()
			.Equal("GetMark", "SetMark", "SetNote");
	}

	/// <summary>
	/// <see cref="AvaloniaPropertyReader.FindProperties" />: a field that registers no property of Avalonia gives none.
	/// </summary>
	[TestCaseSource(nameof(NoPropertySamples))]
	public void FindProperties_Leaves_What_Registers_No_Property_Of_Avalonia(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(AvaloniaTypes + source));

		// Act
		AvaloniaPropertyDeclaration[] properties = [.. AvaloniaPropertyReader.FindProperties(compilation)];

		// Assert
		properties
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="AvaloniaPropertyReader.FindProperties" />: a property comes with the wrapper and the accessors its type
	/// names after it.
	/// </summary>
	[Test]
	public void FindProperties_Pairs_A_Field_With_The_Members_Named_After_Its_Property()
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(
			AvaloniaTypes
			+ """
			class C
			{
				public static readonly Avalonia.StyledProperty<int> SizeProperty = new();

				public static readonly Avalonia.StyledProperty<int> MarkProperty = new();

				public int Size => 0;

				public static int GetMark(object target) => 0;

				public static int GetMark(object target, int fallback) => fallback;

				public static void SetMark(object target, int value) { }
			}
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		// Act
		AvaloniaPropertyDeclaration[] properties = [.. AvaloniaPropertyReader.FindProperties(compilation)];

		// Assert
		properties.Select(static x => x.Name)
			.Should()
			.Equal("Size", "Mark");

		properties.Select(static x => x.Field.Name)
			.Should()
			.Equal("SizeProperty", "MarkProperty");

		properties.Select(static x => x.Wrapper?.Name)
			.Should()
			.Equal("Size", null);

		properties.Select(static x => x.Getter?.Parameters.Length)
			.Should()
			.Equal(null, 1);

		properties.Select(static x => x.Setter?.Name)
			.Should()
			.Equal(null, "SetMark");
	}

	/// <summary>
	/// <see cref="AvaloniaPropertyReader.FindProperties" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindProperties_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(AvaloniaTypes + "class C { public static readonly Avalonia.StyledProperty<int> SizeProperty = new(); }");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample, filePath: filePath);

		// Act
		AvaloniaPropertyDeclaration[] properties = [.. AvaloniaPropertyReader.FindProperties(compilation, "src/")];

		// Assert
		properties
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples whose fields register no property of Avalonia.
	/// </summary>
	private static IEnumerable<TestCaseData> NoPropertySamples()
	{
		yield return new TestCaseData("class C { public readonly Avalonia.StyledProperty<int> SizeProperty = new(); }")
			.SetName("{m}(instance field)");

		yield return new TestCaseData("class C { public static readonly string SizeProperty = string.Empty; }")
			.SetName("{m}(field of another type)");
	}
	#endregion
}
