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
/// Tests of <see cref="FieldReadReader" /> type.
/// </summary>
[TestFixture]
internal sealed class FieldReadReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="FieldReadReader.IsRead" />: each place that takes the value of the field reads it.
	/// </summary>
	[TestCaseSource(nameof(ReadSamples))]
	public void IsRead_Counts_The_Reads_Of_A_Field(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		NamedReference<IFieldSymbol>[] references = [.. NamedReferenceReader.FindReferences<IFieldSymbol>(compilation, ["F"])];

		// Act
		NamedReference<IFieldSymbol>[] reads = [.. references.Where(FieldReadReader.IsRead)];

		// Assert
		reads.Select(static x => x.Syntax.Span)
			.Should()
			.BeEquivalentTo(sample.Spans);
	}

	/// <summary>
	/// <see cref="FieldReadReader.IsRead" />: a place that only writes the field or only names it does not read it.
	/// </summary>
	[TestCaseSource(nameof(NoReadSamples))]
	public void IsRead_Leaves_What_Does_Not_Read_A_Field(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		NamedReference<IFieldSymbol>[] references = [.. NamedReferenceReader.FindReferences<IFieldSymbol>(compilation, ["F"])];

		// Act
		NamedReference<IFieldSymbol>[] others = [.. references.Where(static x => !FieldReadReader.IsRead(x))];

		// Assert
		others.Select(static x => x.Syntax.Span)
			.Should()
			.BeEquivalentTo(sample.Spans);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples that name the field <c>F</c> without a read, each place marked.
	/// </summary>
	private static IEnumerable<TestCaseData> NoReadSamples()
	{
		yield return new TestCaseData("class C { public int F; void M() { [|F|] = 1; } }")
			.SetName("{m}(write)");

		yield return new TestCaseData("class C { public int F; void N(out int a) => a = 1; void M() => N(out [|F|]); }")
			.SetName("{m}(out argument)");

		yield return new TestCaseData("class C { public int F; void N(out int a) => a = 1; void M(C c) => N(out c.[|F|]); }")
			.SetName("{m}(out argument of another object)");

		yield return new TestCaseData("class C { public const int F = 1; string M() => nameof([|F|]); }")
			.SetName("{m}(nameof)");
	}

	/// <summary>
	/// Samples that read the field <c>F</c>, each read marked.
	/// </summary>
	private static IEnumerable<TestCaseData> ReadSamples()
	{
		yield return new TestCaseData("class C { public const int F = 1; int M() => [|F|] + C.[|F|]; }")
			.SetName("{m}(value)");

		yield return new TestCaseData("class C { public int F; void M() { [|F|] += 1; } }")
			.SetName("{m}(compound assignment)");

		yield return new TestCaseData("class C { public int F; void N(ref int a) => a++; void M() => N(ref [|F|]); }")
			.SetName("{m}(ref argument)");

		yield return new TestCaseData(
			"""
			class B { public int Q; }
			class C { public B F = new(); void N(out int a) => a = 1; void M() => N(out [|F|].Q); }
			""")
			.SetName("{m}(out argument reached through the field)");

		yield return new TestCaseData(
			"""
			class B { public int Q; }
			class C { public B F = new(); void M() { [|F|].Q = 1; } }
			""")
			.SetName("{m}(write reached through the field)");
	}
	#endregion
}
