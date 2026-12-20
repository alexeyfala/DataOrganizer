using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Factories;

/// <summary>
/// Creates compilations of sample code and finds the sample property in them.
/// </summary>
internal static class CompilationFactory
{
	#region Methods
	/// <summary>
	/// Creates a compilation of a sample against the core library, with every feature of the language the build compiles
	/// and nullable references on; a compiler error the sample does not mark throws <see cref="ArgumentException" />, as
	/// does a marked one the compiler does not report.
	/// </summary>
	public static CSharpCompilation CreateCompilation(
		MarkedSource source,
		OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary,
		string filePath = "")
	{
		CSharpCompilation compilation = CSharpCompilation.Create(
			nameof(CompilationFactory),
			[CSharpSyntaxTree.ParseText(source.Text, new CSharpParseOptions(LanguageVersion.Preview), filePath)],
			[MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
			new CSharpCompilationOptions(outputKind, nullableContextOptions: NullableContextOptions.Enable));

		MarkedError[] errors =
		[
			.. compilation
				.GetDiagnostics()
				.Where(static x => x.Severity == DiagnosticSeverity.Error)
				.Select(static x => new MarkedError(x.Id, x.Location.SourceSpan))
				.OrderBy(static x => x.Span.Start)
		];

		if (!errors.SequenceEqual(source.Errors))
		{
			throw new ArgumentException(
				$"The compiler reports [{string.Join(", ", errors)}] where the sample marks [{string.Join(", ", source.Errors)}].",
				nameof(source));
		}

		return compilation;
	}

	/// <summary>
	/// Gets the property <c>P</c> of the type <c>C</c> of a compilation.
	/// </summary>
	public static IPropertySymbol GetProperty(Compilation compilation)
	{
		return compilation
			.GetTypeByMetadataName("C")!
			.GetMembers("P")
			.OfType<IPropertySymbol>()
			.Single();
	}
	#endregion
}
