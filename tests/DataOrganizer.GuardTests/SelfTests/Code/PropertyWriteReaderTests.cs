using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
	/// <see cref="PropertyWriteReader.FindWritten" />: a property that the code only reads, or sets while its object is
	/// created (an object initializer, a <c>with</c> expression, a constructor or an <c>init</c> accessor of the object
	/// itself), is not written, nor is it written by a write of a local or of another property of its name.
	/// </summary>
	[TestCase("class C { public int P { get; set; } int M() => P; }")]
	[TestCase("class C { public int P { get; set; } void M() { int P = 0; P = 1; } }")]
	[TestCase("class C { public int P { get; set; } } class D { public int P { get; set; } void M(D d) { d.P = 1; } }")]
	[TestCase("class C { public int P { get; set; } } class D { C M() => new C { P = 1 }; }")]
	[TestCase("class C { public int P { get; set; } } class D { C M() => new() { P = 1 }; }")]
	[TestCase("struct C { public int P { get; set; } } class D { C M(C c) => c with { P = 1 }; }")]
	[TestCase("class C { public int P { get; set; } C() { P = 1; } }")]
	[TestCase("class C { public int P { get; set; } C() { this.P = 1; } }")]
	[TestCase("class C { public int P { get; set; } } class D : C { D() { base.P = 1; } }")]
	[TestCase("class C { public int P { get; set; } public int Q { get => 0; init => P = value; } }")]
	[TestCase("class F { public int Q { get; set; } } class C { public F P { get; set; } = new(); } class D { public C C { get; } = new(); D M() => new() { C = { P = { Q = 1 } } }; }")]
	public void FindWritten_Leaves_A_Property_Set_Only_At_Creation(string source)
	{
		// Arrange
		CSharpCompilation compilation = Compile(source);

		IPropertySymbol property = GetProperty(compilation);

		// Act
		IPropertySymbol[] written = [.. PropertyWriteReader.FindWritten(compilation, [property])];

		// Assert
		written
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="PropertyWriteReader.FindWritten" />: an assignment, a compound assignment, an increment, a deconstruction
	/// or a conditional assignment outside the creation of the object writes its property, as does a write in a
	/// constructor to another object or in a lambda or a local function inside it, a write in a nested initializer and
	/// a write whose property the compilation cannot tell.
	/// </summary>
	[TestCase("class C { public int P { get; set; } void M() { P = 1; } }")]
	[TestCase("class C { public int P { get; set; } } class D { void M(C c) { c.P = 1; } }")]
	[TestCase("class C { public int P { get; set; } } class D { void M(C c) { c.P += 1; } }")]
	[TestCase("class C { public string? P { get; set; } } class D { void M(C c) { c.P ??= string.Empty; } }")]
	[TestCase("class C { public int P { get; set; } } class D { void M(C c) { c.P++; } }")]
	[TestCase("class C { public int P { get; set; } } class D { void M(C c) { --c.P; } }")]
	[TestCase("class C { public int P { get; set; } } class D { void M(C c) { (c.P, int x) = (1, 2); } }")]
	[TestCase("class C { public int P { get; set; } C(C? other) { other?.P = 1; } }")]
	[TestCase("class C { public int P { get; set; } C(C other) { other.P = 1; } }")]
	[TestCase("class C { public int P { get; set; } C() { System.Action set = () => P = 1; } }")]
	[TestCase("class C { public int P { get; set; } C() { void Set() => P = 1; Set(); } }")]
	[TestCase("class C { public int P { get; set; } } class D { public C C { get; } = new(); D M() => new() { C = { P = 1 } }; }")]
	[TestCase("class C { public int P { get; set; } } class D { void M() { Unknown.P = 1; } }")]
	public void FindWritten_Takes_A_Property_Written_After_Creation(string source)
	{
		// Arrange
		CSharpCompilation compilation = Compile(source);

		IPropertySymbol property = GetProperty(compilation);

		// Act
		IPropertySymbol[] written = [.. PropertyWriteReader.FindWritten(compilation, [property])];

		// Assert
		written
			.Should()
			.Equal(property);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Compiles a source against the core library, with every feature of the language the build compiles.
	/// </summary>
	private static CSharpCompilation Compile(string source)
	{
		return CSharpCompilation.Create(
			nameof(PropertyWriteReaderTests),
			[CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
			[MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
	}

	/// <summary>
	/// Gets the property <c>P</c> of the type <c>C</c> of a compilation.
	/// </summary>
	private static IPropertySymbol GetProperty(CSharpCompilation compilation)
	{
		return compilation
			.GetTypeByMetadataName("C")!
			.GetMembers("P")
			.OfType<IPropertySymbol>()
			.Single();
	}
	#endregion
}
