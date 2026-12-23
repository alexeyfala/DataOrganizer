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
/// Tests of <see cref="PropertyReadReader" /> type.
/// </summary>
[TestFixture]
internal sealed class PropertyReadReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="PropertyReadReader.FindReads" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindReads_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse("class C { public int P { get; set; } int M() => P; }");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample, filePath: filePath);

		// Act
		PropertyRead[] reads = [.. PropertyReadReader.FindReads(compilation, ["P"], "src/")];

		// Assert
		reads
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="PropertyReadReader.FindReads" />: a read in code outside a type has no reading type.
	/// </summary>
	[Test]
	public void FindReads_Takes_No_Type_For_A_Read_Outside_A_Type()
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(
			"""
			int value = new C().P;

			class C { public int P { get; set; } }
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample, OutputKind.ConsoleApplication);

		// Act
		PropertyRead[] reads = [.. PropertyReadReader.FindReads(compilation, ["P"])];

		// Assert
		reads.Select(static x => x.Reader)
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="PropertyReadReader.FindReads" />: a read comes with its file and with the innermost type whose code
	/// reads: a nested one, the one of a field initializer or of a deconstruction.
	/// </summary>
	[TestCaseSource(nameof(ReaderSamples))]
	public void FindReads_Takes_The_File_And_The_Type_Of_A_Read(string source, string reader)
	{
		// Arrange
		const string filePath = "src/Sample.cs";

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source), filePath: filePath);

		// Act
		PropertyRead[] reads = [.. PropertyReadReader.FindReads(compilation, ["P"])];

		// Assert
		reads.Select(static x => x.Reader?.Name)
			.Should()
			.Equal(reader);

		reads.Select(static x => x.FilePath)
			.Should()
			.Equal(filePath);
	}

	/// <summary>
	/// <see cref="PropertyReadReader.Reads" />: each read of the property is found at its place.
	/// </summary>
	[TestCaseSource(nameof(ReadSamples))]
	public void Reads_Counts_The_Reads_Of_The_Property(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		IPropertySymbol property = CompilationFactory.GetProperty(compilation);

		// Act
		PropertyRead[] reads = [.. PropertyReadReader.FindReads(compilation, ["P"])];

		// Assert
		reads.Where(x => PropertyReadReader.Reads(x, property, types)).Select(static x => x.Span)
			.Should()
			.BeEquivalentTo(sample.Spans);
	}

	/// <summary>
	/// <see cref="PropertyReadReader.Reads" />: a write, a mention without a read and a read of another member are no read
	/// of the property.
	/// </summary>
	[TestCaseSource(nameof(NoReadSamples))]
	public void Reads_Leaves_What_Does_Not_Read_The_Property(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		IPropertySymbol property = CompilationFactory.GetProperty(compilation);

		// Act
		PropertyRead[] reads = [.. PropertyReadReader.FindReads(compilation, ["P"])];

		// Assert
		reads.Where(x => PropertyReadReader.Reads(x, property, types))
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples where nothing reads the property <c>P</c> of <c>C</c>.
	/// </summary>
	private static IEnumerable<TestCaseData> NoReadSamples()
	{
		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.P = 1; } }
			""")
			.SetName("{m}(write)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C? c) { c?.P = 1; } }
			""")
			.SetName("{m}(conditional write)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { C M() => new() { P = 1 }; }
			""")
			.SetName("{m}(object initializer)");

		yield return new TestCaseData(
			"""
			record C { public int P { get; init; } }
			class D { C M(C c) => c with { P = 1 }; }
			""")
			.SetName("{m}(with expression)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { (c.P, int x) = (1, 2); } }
			""")
			.SetName("{m}(target of a deconstruction)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { string M() => nameof(C.P); }
			""")
			.SetName("{m}(nameof)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }

			/// <see cref="C.P" />
			class D { }
			""")
			.SetName("{m}(cref)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { public int P { get; set; } int M(D d) => d.P; }
			""")
			.SetName("{m}(property of another type)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void P(int a) { } void M() { {|CS7036:P|}(); } }
			""")
			.SetName("{m}(method of the name)");

		yield return new TestCaseData(
			"""
			interface C { int P { get; } }
			class D : C { public int P => 0; }
			class E { int M(D d) => d.P; }
			""")
			.SetName("{m}(implementation of an interface member)");

		yield return new TestCaseData(
			"""
			interface I { int P { get; } }
			class C { public int P => 0; }
			class D : C, I { public new int P => 1; }
			class E { int M(I i) => i.P; }
			""")
			.SetName("{m}(interface member a derived class implements itself)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { string M() => nameof({|CS0103:Unknown|}.P); }
			""")
			.SetName("{m}(nameof of a name the compilation cannot tell)");

		yield return new TestCaseData(
			"""
			record C(int P, int Q) { public void Deconstruct(out int P, out int Q) { P = 0; Q = 0; } }
			class D { void M(C c) { var (p, q) = c; } }
			""")
			.SetName("{m}(hand-written Deconstruct)");
	}

	/// <summary>
	/// Samples where the property <c>P</c> of <c>C</c> is read once, each with the name of the type that reads it.
	/// </summary>
	private static IEnumerable<TestCaseData> ReaderSamples()
	{
		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { class E { int M(C c) => c.P; } }
			""",
			"E")
			.SetName("{m}(nested type)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { static System.Func<C, int> F = c => c.P; }
			""",
			"D")
			.SetName("{m}(field initializer)");

		yield return new TestCaseData(
			"""
			record C(int P, int Q);
			class D { void M(C c) { var (p, q) = c; } }
			""",
			"D")
			.SetName("{m}(deconstruction)");
	}

	/// <summary>
	/// Samples where the property <c>P</c> of <c>C</c> is read, each read marked.
	/// </summary>
	private static IEnumerable<TestCaseData> ReadSamples()
	{
		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { int M(C c) => c.[|P|] + c.[|P|]; }
			""")
			.SetName("{m}(value)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.[|P|] += 1; } }
			""")
			.SetName("{m}(compound assignment)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.[|P|]++; } }
			""")
			.SetName("{m}(increment)");

		yield return new TestCaseData(
			"""
			class C { public string? P { get; set; } }
			class D { void M(C c) { c.[|P|] ??= string.Empty; } }
			""")
			.SetName("{m}(coalescing assignment)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { bool M(C c) => c is { [|P|]: 1 }; }
			""")
			.SetName("{m}(property pattern)");

		yield return new TestCaseData(
			"""
			class F { public int Q { get; set; } }
			class C { public F P { get; } = new(); }
			class D { C M() => new() { [|P|] = { Q = 1 } }; }
			""")
			.SetName("{m}(members filled in place)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { System.Func<C, int> M() => c => c.[|P|]; }
			""")
			.SetName("{m}(lambda)");

		yield return new TestCaseData(
			"""
			class C { public static int P { get; } }
			class D { int M() => C.[|P|]; }
			""")
			.SetName("{m}(static property)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { void M(C c) { c.{|CS1955:[|P|]|}(); } }
			""")
			.SetName("{m}(call of the value)");

		yield return new TestCaseData(
			"""
			class B { public virtual int P => 0; }
			class C : B { public override int P => 1; }
			class D { int M(B b) => b.[|P|]; }
			""")
			.SetName("{m}(base member)");

		yield return new TestCaseData(
			"""
			class C { public virtual int P => 0; }
			class D : C { public override int P => 1; }
			class E { int M(D d) => d.[|P|]; }
			""")
			.SetName("{m}(override)");

		yield return new TestCaseData(
			"""
			interface I { int P { get; } }
			class C : I { public int P => 0; }
			class D { int M(I i) => i.[|P|]; }
			""")
			.SetName("{m}(interface member)");

		yield return new TestCaseData(
			"""
			interface I<T> { T P { get; } }
			class C : I<int> { public int P => 0; }
			class D { int M(I<int> i) => i.[|P|]; }
			""")
			.SetName("{m}(generic interface member)");

		yield return new TestCaseData(
			"""
			interface I { int P { get; } }
			abstract class B : I { public abstract int P { get; } }
			class C : B { public override int P => 1; }
			class D { int M(I i) => i.[|P|]; }
			""")
			.SetName("{m}(interface member of a base class)");

		yield return new TestCaseData(
			"""
			interface I { int P { get; } }
			class C { public int P => 0; }
			class D : C, I { }
			class E { int M(I i) => i.[|P|]; }
			""")
			.SetName("{m}(interface member of a derived class)");

		yield return new TestCaseData(
			"""
			record C(int P, int Q);
			class D { void M(C c) { var (p, q) = [|c|]; } }
			""")
			.SetName("{m}(deconstruction)");

		yield return new TestCaseData(
			"""
			record C(int P, int Q);
			class D { void M(C[] items) { foreach (var (p, q) in [|items|]) { } } }
			""")
			.SetName("{m}(deconstruction in a loop)");

		yield return new TestCaseData(
			"""
			record C(int P, int Q);
			class D { void M(C c) { (var (p, q), var r) = [|(c, 1)|]; } }
			""")
			.SetName("{m}(nested deconstruction)");

		yield return new TestCaseData(
			"""
			record C(int P);
			record D(int P, int Q) : C(P);
			class E { void M(D d) { var (p, q) = [|d|]; } }
			""")
			.SetName("{m}(deconstruction of a derived record)");

		yield return new TestCaseData(
			"""
			class C { public int P { get; set; } }
			class D { int M() => {|CS0103:Unknown|}.[|P|]; }
			""")
			.SetName("{m}(name the compilation cannot tell)");
	}
	#endregion
}
