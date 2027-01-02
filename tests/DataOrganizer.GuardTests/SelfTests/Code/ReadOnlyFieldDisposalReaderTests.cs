using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="ReadOnlyFieldDisposalReader" /> type.
/// </summary>
[TestFixture]
internal sealed class ReadOnlyFieldDisposalReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="ReadOnlyFieldDisposalReader.FindDisposals" />: a call that disposes a read-only field is found in every
	/// form and in every part of the type.
	/// </summary>
	[TestCaseSource(nameof(DisposalSamples))]
	public void FindDisposals_Finds_The_Disposals(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		// Act
		InvocationExpressionSyntax[] found =
		[
			.. ReadOnlyFieldDisposalReader.FindDisposals(compilation, compilation.GetTypeByMetadataName("C")!)
		];

		// Assert
		found.Select(static x => x.Span)
			.Should()
			.Equal(sample.Spans);
	}

	/// <summary>
	/// <see cref="ReadOnlyFieldDisposalReader.FindDisposals" />: another object disposed, another method of the field and
	/// the code of another type are left out.
	/// </summary>
	[TestCaseSource(nameof(OtherSamples))]
	public void FindDisposals_Leaves_Out_The_Rest(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		InvocationExpressionSyntax[] found =
		[
			.. ReadOnlyFieldDisposalReader.FindDisposals(compilation, compilation.GetTypeByMetadataName("C")!)
		];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples whose type <c>C</c> disposes a read-only field, each call marked.
	/// </summary>
	private static IEnumerable<TestCaseData> DisposalSamples()
	{
		yield return new TestCaseData("class C { readonly System.IO.MemoryStream _f = new(); void M() { [|_f.Dispose()|]; [|this._f.Dispose()|]; } }")
			.SetName("{m}(plain)");

		yield return new TestCaseData("class C { readonly System.IO.MemoryStream? _f; void M() { _f?[|.Dispose()|]; } }")
			.SetName("{m}(conditional)");

		yield return new TestCaseData("class C { readonly System.IO.MemoryStream _f = new(); void M() { [|_f.DisposeAsync()|]; } }")
			.SetName("{m}(asynchronous)");

		yield return new TestCaseData(
			"""
			static class E { public static void DisposeWith(this System.IDisposable item, object owner) { } }
			class C { readonly System.IO.MemoryStream _f = new(); void M() { [|_f.DisposeWith(this)|]; } }
			""")
			.SetName("{m}(handed to another disposable)");

		yield return new TestCaseData(
			"partial class C { readonly System.IO.MemoryStream _f = new(); } partial class C { void M() { [|_f.Dispose()|]; } }")
			.SetName("{m}(another part of the type)");

		yield return new TestCaseData(
			"class B { protected readonly System.IO.MemoryStream F = new(); } class C : B { void M() { [|F.Dispose()|]; } }")
			.SetName("{m}(field of the base class)");
	}

	/// <summary>
	/// Samples whose type <c>C</c> disposes no read-only field.
	/// </summary>
	private static IEnumerable<TestCaseData> OtherSamples()
	{
		yield return new TestCaseData("class C { System.IO.MemoryStream? _f; void M() { _f?.Dispose(); _f = new(); } }")
			.SetName("{m}(field created anew)");

		yield return new TestCaseData("class C { void M() { System.IO.MemoryStream f = new(); f.Dispose(); } }")
			.SetName("{m}(local)");

		yield return new TestCaseData("class C { readonly System.IO.MemoryStream _f = new(); void M() { _f.Flush(); _f?.Flush(); } }")
			.SetName("{m}(another method)");

		yield return new TestCaseData("class C { void Dispose() { } void M() { Dispose(); } }")
			.SetName("{m}(method of the type itself)");

		yield return new TestCaseData("class B { readonly System.IO.MemoryStream _f = new(); void M() { _f.Dispose(); } } class C { }")
			.SetName("{m}(another type)");
	}
	#endregion
}
