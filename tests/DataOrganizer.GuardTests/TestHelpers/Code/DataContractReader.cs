using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the data contracts of a compilation: the declared types whose values System.Text.Json, XmlSerializer, Mapster or
/// Entity Framework Core create, read and write through their public members.
/// </summary>
internal static class DataContractReader
{
	#region Data
	/// <summary>
	/// Metadata name of the serializer of XML, whose constructor takes the type of a data contract.
	/// </summary>
	private const string XmlSerializerName = "System.Xml.Serialization.XmlSerializer";

	/// <summary>
	/// Metadata names of the types of the libraries whose generic members take a data contract as a type argument.
	/// </summary>
	private static readonly string[] LibraryTypeNames =
	[
		"Mapster.TypeAdapter",
		"Mapster.TypeAdapterConfig",
		"MapsterMapper.IMapper",
		"Microsoft.EntityFrameworkCore.DbContext",
		"Microsoft.EntityFrameworkCore.DbSet`1",
		"Microsoft.EntityFrameworkCore.ModelBuilder",
		"System.Text.Json.JsonSerializer"
	];
	#endregion

	#region Methods
	/// <summary>
	/// Finds the data contracts that the files under the path hand to the libraries, every file by default, each as
	/// declared; a contract that generic code passes on to a library counts too.
	/// </summary>
	public static IEnumerable<INamedTypeSymbol> FindTypes(Compilation compilation, string pathPrefix = "")
	{
		SemanticModel[] models =
		[
			.. compilation
				.SyntaxTrees
				.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
				.Select(x => compilation.GetSemanticModel(x))
		];

		ILookup<ISymbol?, ITypeSymbol> arguments = models
			.SelectMany(EnumerateTypeArguments)
			.ToLookup(static x => x.Key, static x => x.Value, SymbolEqualityComparer.Default);

		IEnumerable<ITypeSymbol> handed = models.SelectMany(EnumerateHandedTypes);

		INamedTypeSymbol[] declared = [.. DeclaredTypeReader.FindTypes(compilation, pathPrefix)];

		return CollectContracts(declared, CollectRoots(handed, arguments));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Collects the declared types that a library meets when it handles the roots.
	/// </summary>
	private static HashSet<INamedTypeSymbol> CollectContracts(INamedTypeSymbol[] declared, IEnumerable<INamedTypeSymbol> roots)
	{
		HashSet<INamedTypeSymbol> contracts = [with(SymbolEqualityComparer.Default), .. roots];

		Queue<INamedTypeSymbol> pending = new(contracts);

		while (pending.TryDequeue(out INamedTypeSymbol? type))
		{
			IEnumerable<ITypeSymbol> related = type
				.GetMembers()
				.OfType<IPropertySymbol>()
				.Where(static x => !x.IsStatic)
				.Select(static x => x.Type)
				.Concat(declared.Where(x => SymbolEqualityComparer.Default.Equals(x.BaseType?.OriginalDefinition, type)))
				.Append(type.BaseType)
				.OfType<ITypeSymbol>();

			foreach (INamedTypeSymbol contract in related.SelectMany(TypeParts.Enumerate).OfType<INamedTypeSymbol>().Where(IsDeclared))
			{
				if (contracts.Add(contract.OriginalDefinition))
				{
					pending.Enqueue(contract.OriginalDefinition);
				}
			}
		}

		return contracts;
	}

	/// <summary>
	/// Collects the declared types that the libraries take, through the generic code that passes them on.
	/// </summary>
	private static HashSet<INamedTypeSymbol> CollectRoots(IEnumerable<ITypeSymbol> handed, ILookup<ISymbol?, ITypeSymbol> arguments)
	{
		HashSet<INamedTypeSymbol> roots = [with(SymbolEqualityComparer.Default)];

		HashSet<ITypeParameterSymbol> followed = [with(SymbolEqualityComparer.Default)];

		Queue<ITypeSymbol> pending = new(handed);

		while (pending.TryDequeue(out ITypeSymbol? type))
		{
			foreach (ITypeSymbol part in TypeParts.Enumerate(type))
			{
				if (part is INamedTypeSymbol named && IsDeclared(named))
				{
					roots.Add(named.OriginalDefinition);
				}
				else if (part is ITypeParameterSymbol parameter)
				{
					foreach (ITypeParameterSymbol twin in EnumerateTwins(parameter).Where(followed.Add))
					{
						foreach (ITypeSymbol argument in arguments[twin])
						{
							pending.Enqueue(argument);
						}
					}
				}
			}
		}

		return roots;
	}

	/// <summary>
	/// Enumerates the types that the code of a tree hands to the libraries.
	/// </summary>
	private static IEnumerable<ITypeSymbol> EnumerateHandedTypes(SemanticModel model)
	{
		foreach (ExpressionSyntax expression in model.SyntaxTree.GetRoot().DescendantNodes().OfType<ExpressionSyntax>())
		{
			if (model.GetSymbolInfo(expression).Symbol is not IMethodSymbol method)
			{
				continue;
			}

			INamedTypeSymbol type = method.ContainingType;

			string typeName = IlTypeReferenceReader.GetFullName(type.OriginalDefinition);

			if (LibraryTypeNames.Contains(typeName))
			{
				foreach (ITypeSymbol argument in method.TypeArguments.Concat(type.TypeArguments))
				{
					yield return argument;
				}
			}
			else if (typeName == XmlSerializerName && expression is BaseObjectCreationExpressionSyntax { ArgumentList: { } list })
			{
				foreach (TypeOfExpressionSyntax operand in list.Arguments.Select(static x => x.Expression).OfType<TypeOfExpressionSyntax>())
				{
					if (model.GetTypeInfo(operand.Type).Type is { } argument)
					{
						yield return argument;
					}
				}
			}
		}
	}

	/// <summary>
	/// Enumerates a type parameter of a method and the type parameters at its place in the members of interfaces the
	/// method implements and in the methods it overrides.
	/// </summary>
	private static IEnumerable<ITypeParameterSymbol> EnumerateTwins(ITypeParameterSymbol parameter)
	{
		yield return parameter.OriginalDefinition;

		if (parameter.DeclaringMethod?.OriginalDefinition is not { } method)
		{
			yield break;
		}

		IEnumerable<IMethodSymbol> implemented = method
			.ContainingType
			.AllInterfaces
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(x => SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(x)?.OriginalDefinition, method));

		for (IMethodSymbol? overridden = method.OverriddenMethod; overridden is not null; overridden = overridden.OverriddenMethod)
		{
			implemented = implemented.Append(overridden);
		}

		foreach (IMethodSymbol twin in implemented)
		{
			yield return twin.OriginalDefinition.TypeParameters[parameter.Ordinal];
		}
	}

	/// <summary>
	/// Enumerates the type arguments that the code of a tree gives to the type parameters of declared generic members and
	/// types.
	/// </summary>
	private static IEnumerable<KeyValuePair<ITypeParameterSymbol, ITypeSymbol>> EnumerateTypeArguments(SemanticModel model)
	{
		IEnumerable<ISymbol> named = model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.OfType<ExpressionSyntax>()
			.Select(x => model.GetSymbolInfo(x).Symbol)
			.OfType<ISymbol>();

		foreach (ISymbol symbol in named)
		{
			if (symbol is IMethodSymbol method)
			{
				foreach (KeyValuePair<ITypeParameterSymbol, ITypeSymbol> pair in Pair(method.TypeParameters, method.TypeArguments))
				{
					yield return pair;
				}
			}

			if ((symbol as INamedTypeSymbol ?? symbol.ContainingType) is { } type)
			{
				foreach (KeyValuePair<ITypeParameterSymbol, ITypeSymbol> pair in Pair(type.TypeParameters, type.TypeArguments))
				{
					yield return pair;
				}
			}
		}
	}

	/// <summary>
	/// Tells whether a type is declared in the code of the compilation.
	/// </summary>
	private static bool IsDeclared(INamedTypeSymbol type) => type.Locations.Any(static x => x.IsInSource);

	/// <summary>
	/// Pairs the type parameters of a member or a type with its type arguments, a parameter as declared.
	/// </summary>
	private static IEnumerable<KeyValuePair<ITypeParameterSymbol, ITypeSymbol>> Pair(IReadOnlyList<ITypeParameterSymbol> parameters, IReadOnlyList<ITypeSymbol> typeArguments)
	{
		return parameters.Zip(typeArguments, static (parameter, argument) => KeyValuePair.Create(parameter.OriginalDefinition, argument));
	}
	#endregion
}
