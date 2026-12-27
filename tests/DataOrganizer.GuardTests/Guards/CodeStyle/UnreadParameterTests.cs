using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the parameters of the interface, abstract and virtual methods of the application, which IDE0060 leaves out,
/// against having no implementation that reads them; the implementations of the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnreadParameterTests
{
	#region Methods
	/// <summary>
	/// A parameter of a method that the application implements or overrides is read by one of the bodies, the own body of
	/// a virtual method among them.
	/// </summary>
	[Test]
	public void Parameters_Are_Read()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation, RepositoryFiles.SourcePrefix)];

		IMethodSymbol[] methods = [.. EnumerateMethods(types)];

		// Act
		ILookup<IMethodSymbol, IMethodSymbol> implementations = methods
			.Where(static x => !x.IsAbstract)
			.SelectMany(x => CallTargetReader
				.FindTargets(x, types)
				.Select(target => KeyValuePair.Create(target, x)))
			.ToLookup<KeyValuePair<IMethodSymbol, IMethodSymbol>, IMethodSymbol, IMethodSymbol>(
				static x => x.Key,
				static x => x.Value,
				SymbolEqualityComparer.Default);

		IMethodSymbol[] implemented =
		[
			.. methods.Where(x => implementations.Contains(x) && IsFirstDeclaration(x, types))
		];

		string[] unread =
		[
			.. implemented
				.SelectMany(x => FindUnread(compilation, x, implementations[x]))
				.Select(static x => SymbolDescription.Describe(x.ContainingSymbol, $"{x.ContainingSymbol.Name}({x.Name})"))
		];

		// Assert
		implemented
			.Should()
			.NotBeEmpty();

		unread
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the methods with parameters that the types declare, explicit implementations included.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateMethods(INamedTypeSymbol[] types)
	{
		return types
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(static x => x is { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation, Parameters.Length: > 0 });
	}

	/// <summary>
	/// Finds the parameters of a method that none of its implementations reads.
	/// </summary>
	private static IEnumerable<IParameterSymbol> FindUnread(
		Compilation compilation,
		IMethodSymbol method,
		IEnumerable<IMethodSymbol> implementations)
	{
		HashSet<int>[] unread =
		[
			.. implementations.Select(x => ParameterReadReader
				.FindUnread(compilation, x)
				.Select(static parameter => parameter.Ordinal)
				.ToHashSet())
		];

		return method
			.Parameters
			.Where(x => unread.All(ordinals => ordinals.Contains(x.Ordinal)));
	}

	/// <summary>
	/// Tells whether a method may be implemented or overridden and takes its parameters from no other member.
	/// </summary>
	private static bool IsFirstDeclaration(IMethodSymbol method, INamedTypeSymbol[] types)
	{
		return (method.IsAbstract || method.IsVirtual) && CallTargetReader.FindTargets(method, types).Count() == 1;
	}
	#endregion
}
