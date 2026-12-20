using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the optional parameters and the cancellation tokens of the application against having no call that gives them
/// a value; the calls of the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnpassedParameterTests
{
	#region Data
	/// <summary>
	/// Start of the names of the attributes whose parameters the compiler fills.
	/// </summary>
	private const string CallerAttributePrefix = "System.Runtime.CompilerServices.Caller";

	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";
	#endregion

	#region Methods
	/// <summary>
	/// An optional parameter or a cancellation token of a method that the application calls gets a value other than its
	/// default from one of those calls; a call through an interface or a base member counts for the implementations and the
	/// overrides.
	/// </summary>
	[Test]
	public void Optional_Parameters_And_Tokens_Are_Passed()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation, SourcePrefix)];

		IMethodSymbol[] methods = [.. EnumerateMethods(types)];

		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation, SourcePrefix)];

		// Act
		ILookup<IMethodSymbol, MethodCall> callsByMethod = calls
			.Where(static x => x.Method is not null)
			.ToLookup<MethodCall, IMethodSymbol>(static x => x.Method!, SymbolEqualityComparer.Default);

		HashSet<string> calledNames =
		[
			.. calls
				.Where(static x => x.Method is null)
				.Select(static x => x.Name)
		];

		string[] unpassed =
		[
			.. methods
				.Where(x => !calledNames.Contains(x.Name))
				.SelectMany(x => FindUnpassed(x, types, callsByMethod))
				.Select(static x => SymbolDescription.Describe(x.ContainingSymbol, $"{x.ContainingSymbol.Name}({x.Name})"))
		];

		// Assert
		methods
			.Should()
			.NotBeEmpty();

		unpassed
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the methods of the application that the guard checks.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateMethods(INamedTypeSymbol[] types)
	{
		return types
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(x => x is { MethodKind: MethodKind.Ordinary, IsImplicitlyDeclared: false }
				&& x.Parameters.Any(IsChecked)
				&& !CallTargetReader.ServesLibrary(x, types));
	}

	/// <summary>
	/// Finds the checked parameters of a method that no call gives a value; none when no call reaches the method or a
	/// call may give every parameter.
	/// </summary>
	private static IEnumerable<IParameterSymbol> FindUnpassed(
		IMethodSymbol method,
		INamedTypeSymbol[] types,
		ILookup<IMethodSymbol, MethodCall> callsByMethod)
	{
		MethodCall[] calls =
		[
			.. CallTargetReader
				.FindTargets(method, types)
				.SelectMany(x => callsByMethod[x])
		];

		if (calls.Length == 0 || calls.Any(static x => x.Passed is null))
		{
			return [];
		}

		return method
			.Parameters
			.Where(IsChecked)
			.Where(x => !calls.Any(call => call.Passed!.Contains(x.Ordinal)));
	}

	/// <summary>
	/// Tells whether the guard checks a parameter: a cancellation token, or an optional one that the compiler does not fill.
	/// </summary>
	private static bool IsChecked(IParameterSymbol parameter)
	{
		return parameter.Type.ToDisplayString() == typeof(CancellationToken).FullName
			|| (parameter.IsOptional
				&& !parameter
					.GetAttributes()
					.Any(static x => x.AttributeClass?.ToDisplayString().StartsWith(CallerAttributePrefix, StringComparison.Ordinal) == true));
	}
	#endregion
}
