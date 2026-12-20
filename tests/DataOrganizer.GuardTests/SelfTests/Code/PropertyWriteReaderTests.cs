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
/// Tests of <see cref="PropertyWriteReader" /> type.
/// </summary>
[TestFixture]
internal sealed class PropertyWriteReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="PropertyWriteReader.FindWrites" />: each write after the creation of the object is found at its place.
	/// </summary>
	[TestCaseSource(nameof(WritesAfterCreation))]
	public void FindWrites_Finds_The_Writes_After_Creation(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		IPropertySymbol property = CompilationFactory.GetProperty(compilation);

		// Act
		PropertyWrite[] writes = [.. PropertyWriteReader.FindWrites(compilation, ["P"])];

		// Assert
		writes.Where(x => !x.IsAtCreation && PropertyWriteReader.Writes(x, property)).Select(static x => x.Span)
			.Should()
			.BeEquivalentTo(sample.Spans);
	}

	/// <summary>
	/// <see cref="PropertyWriteReader.FindWrites" />: each write at the creation of the object is found at its place.
	/// </summary>
	[TestCaseSource(nameof(WritesAtCreation))]
	public void FindWrites_Finds_The_Writes_At_Creation(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		IPropertySymbol property = CompilationFactory.GetProperty(compilation);

		// Act
		PropertyWrite[] writes = [.. PropertyWriteReader.FindWrites(compilation, ["P"])];

		// Assert
		writes.Where(x => x.IsAtCreation && PropertyWriteReader.Writes(x, property)).Select(static x => x.Span)
			.Should()
			.BeEquivalentTo(sample.Spans);
	}

	/// <summary>
	/// <see cref="PropertyWriteReader.FindWrites" />: a read, a local of the name and a write of another member are no write
	/// of the property.
	/// </summary>
	[TestCaseSource(nameof(NoWriteSamples))]
	public void FindWrites_Leaves_What_Writes_No_Property(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		IPropertySymbol property = CompilationFactory.GetProperty(compilation);

		// Act
		PropertyWrite[] writes = [.. PropertyWriteReader.FindWrites(compilation, ["P"])];

		// Assert
		writes.Where(x => PropertyWriteReader.Writes(x, property))
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="PropertyWriteReader.FindWrites" />: a write in code outside a type has no writing type.
	/// </summary>
	[Test]
	public void FindWrites_Takes_No_Type_For_A_Write_Outside_A_Type()
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(
			"""
			new C().P = 1;

			class C { public int P { get; set; } }
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample, OutputKind.ConsoleApplication);

		// Act
		PropertyWrite[] writes = [.. PropertyWriteReader.FindWrites(compilation, ["P"])];

		// Assert
		writes.Select(static x => x.Writer)
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="PropertyWriteReader.FindWrites" />: a write comes with its file and with the innermost type whose code
	/// writes: a nested one, or the one of a field initializer.
	/// </summary>
	[TestCaseSource(nameof(WriterSamples))]
	public void FindWrites_Takes_The_File_And_The_Type_Of_A_Write(string source, string writer)
	{
		// Arrange
		const string filePath = "src/Sample.cs";

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source), filePath: filePath);

		// Act
		PropertyWrite[] writes = [.. PropertyWriteReader.FindWrites(compilation, ["P"])];

		// Assert
		writes.Select(static x => x.Writer?.Name)
			.Should()
			.Equal(writer);

		writes.Select(static x => x.FilePath)
			.Should()
			.Equal(filePath);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples where nothing writes the property <c>P</c> of <c>C</c>.
	/// </summary>
	private static IEnumerable<TestCaseData> NoWriteSamples()
	{
		yield return new TestCaseData("class C { public int P { get; set; } int M() => P; }")
			.SetName("{m}(read)");

		yield return new TestCaseData("class C { public int P { get; set; } void M() { int P = 0; P = 1; } }")
			.SetName("{m}(local of the name)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { public int P { get; set; } void M(D d) { d.P = 1; } }
			""")
			.SetName("{m}(property of another type)");

		yield return new TestCaseData(
			"""
			class F { public int Q { get; set; } }
			class C { public F P { get; set; } = new(); }
			class D { public C C { get; } = new(); D M() => new() { C = { P = { Q = 1 } } }; }
			""")
			.SetName("{m}(member filled in place)");
	}

	/// <summary>
	/// Samples where the property <c>P</c> of <c>C</c> is written once, each with the name of the type that writes it.
	/// </summary>
	private static IEnumerable<TestCaseData> WriterSamples()
	{
		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { class E { void M(C c) { c.P = 1; } } }
			""",
			"E")
			.SetName("{m}(nested type)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { static C F = new() { P = 1 }; }
			""",
			"D")
			.SetName("{m}(field initializer)");
	}

	/// <summary>
	/// Samples where the property <c>P</c> of <c>C</c> is written after its object is created, each write marked.
	/// </summary>
	private static IEnumerable<TestCaseData> WritesAfterCreation()
	{
		yield return new TestCaseData("class C { public int P { get; set; } void M() { [|P|] = 1; } }")
			.SetName("{m}(own method)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.[|P|] = 1; } }
			""")
			.SetName("{m}(other object)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.[|P|] += 1; } }
			""")
			.SetName("{m}(compound assignment)");

		yield return new TestCaseData(
			"""
			class C { public string? P { get; set; } }
			class D { void M(C c) { c.[|P|] ??= string.Empty; } }
			""")
			.SetName("{m}(coalescing assignment)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.[|P|]++; } }
			""")
			.SetName("{m}(increment)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { --c.[|P|]; } }
			""")
			.SetName("{m}(decrement)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { (c.[|P|], int x) = (1, 2); } }
			""")
			.SetName("{m}(deconstruction)");

		yield return new TestCaseData("class C { public int P { get; set; } C(C? other) { other?.[|P|] = 1; } }")
			.SetName("{m}(conditional write in a constructor)");

		yield return new TestCaseData("class C { public int P { get; set; } C(C other) { other.[|P|] = 1; } }")
			.SetName("{m}(other object in a constructor)");

		yield return new TestCaseData("class C { public int P { get; set; } C() { System.Action set = () => [|P|] = 1; } }")
			.SetName("{m}(lambda in a constructor)");

		yield return new TestCaseData("class C { public int P { get; set; } C() { void Set() => [|P|] = 1; Set(); } }")
			.SetName("{m}(local function in a constructor)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { public C C { get; } = new(); D M() => new() { C = { [|P|] = 1 } }; }
			""")
			.SetName("{m}(nested initializer)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M() { {|CS0103:Unknown|}.[|P|] = 1; } }
			""")
			.SetName("{m}(name the compilation cannot tell)");
	}

	/// <summary>
	/// Samples where the property <c>P</c> of <c>C</c> is written at the creation of its object, each write marked.
	/// </summary>
	private static IEnumerable<TestCaseData> WritesAtCreation()
	{
		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { C M() => new C { [|P|] = 1 }; }
			""")
			.SetName("{m}(object initializer)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { C M() => new() { [|P|] = 1 }; }
			""")
			.SetName("{m}(target-typed object initializer)");

		yield return new TestCaseData(
			"""
			struct C { public int P { get; set; } }
			class D { C M(C c) => c with { [|P|] = 1 }; }
			""")
			.SetName("{m}(with expression)");

		yield return new TestCaseData("class C { public int P { get; set; } C() { [|P|] = 1; } }")
			.SetName("{m}(own constructor)");

		yield return new TestCaseData("class C { public int P { get; set; } C() { this.[|P|] = 1; } }")
			.SetName("{m}(own constructor through this)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D : C { D() { base.[|P|] = 1; } }
			""")
			.SetName("{m}(constructor through base)");

		yield return new TestCaseData("class C { public int P { get; set; } public int Q { get => 0; init => [|P|] = value; } }")
			.SetName("{m}(init accessor)");
	}
	#endregion
}
