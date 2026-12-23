using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using System;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Factories;

/// <summary>
/// Creates compilations of sample code, finds the sample members in them and loads them as assemblies.
/// </summary>
internal static class CompilationFactory
{
	#region Methods
	/// <summary>
	/// Creates a compilation of a sample against the core library, the expression trees of LINQ and the given references,
	/// with every feature of the language the build compiles, unsafe code allowed and nullable references on; a compiler
	/// error the sample does not mark throws <see cref="ArgumentException" />, as does a marked one the compiler does not
	/// report.
	/// </summary>
	public static CSharpCompilation CreateCompilation(
		MarkedSource source,
		OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary,
		string filePath = "",
		params MetadataReference[] references)
	{
		string runtimeFolder = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

		// The expression trees name the types of reflection through the facade of the runtime.
		CSharpCompilation compilation = CSharpCompilation.Create(
			nameof(CompilationFactory),
			[CSharpSyntaxTree.ParseText(source.Text, new CSharpParseOptions(LanguageVersion.Preview), filePath)],
			[
				MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
				MetadataReference.CreateFromFile(Path.Combine(runtimeFolder, "System.Runtime.dll")),
				MetadataReference.CreateFromFile(typeof(Expression).Assembly.Location),
				.. references
			],
			new CSharpCompilationOptions(
				outputKind,
				allowUnsafe: true,
				nullableContextOptions: NullableContextOptions.Enable));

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
	/// Compiles a compilation into the image of an assembly; one that does not compile throws
	/// <see cref="ArgumentException" />.
	/// </summary>
	public static byte[] Emit(Compilation compilation)
	{
		using MemoryStream image = new();

		EmitResult result = compilation.Emit(image);

		if (!result.Success)
		{
			throw new ArgumentException($"The compilation does not compile: {string.Join(", ", result.Diagnostics)}.", nameof(compilation));
		}

		return image.ToArray();
	}

	/// <summary>
	/// Gets the method of the given name of the type <c>C</c> of a compilation.
	/// </summary>
	public static IMethodSymbol GetMethod(Compilation compilation, string name)
	{
		return compilation
			.GetTypeByMetadataName("C")!
			.GetMembers(name)
			.OfType<IMethodSymbol>()
			.Single();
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

	/// <summary>
	/// Compiles a compilation into an assembly and loads it.
	/// </summary>
	public static Assembly LoadAssembly(Compilation compilation) => Assembly.Load(Emit(compilation));
	#endregion
}
