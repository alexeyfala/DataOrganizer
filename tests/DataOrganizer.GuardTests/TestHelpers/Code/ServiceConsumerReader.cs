using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the places that take services of the container: the parameters of constructors and the requests to a service
/// provider.
/// </summary>
internal static class ServiceConsumerReader
{
	#region Data
	/// <summary>
	/// Methods of a service provider that give a service under the key in their last argument.
	/// </summary>
	private static readonly string[] KeyedRequestNames =
	[
		nameof(ServiceProviderKeyedServiceExtensions.GetKeyedService),
		nameof(ServiceProviderKeyedServiceExtensions.GetKeyedServices),
		nameof(ServiceProviderKeyedServiceExtensions.GetRequiredKeyedService)
	];

	/// <summary>
	/// Methods of a service provider that give a service without a key.
	/// </summary>
	private static readonly string[] RequestNames =
	[
		nameof(ServiceProviderServiceExtensions.GetRequiredService),
		nameof(ServiceProviderServiceExtensions.GetService),
		nameof(ServiceProviderServiceExtensions.GetServices)
	];

	/// <summary>
	/// Generic types a service comes in when it is taken late or with all its registrations.
	/// </summary>
	private static readonly string[] Wrappers = ["Func", "IEnumerable", "Lazy"];
	#endregion

	#region Methods
	/// <summary>
	/// Finds the consumers in the C# code and in the markup of the application.
	/// </summary>
	public static IEnumerable<ServiceConsumer> FindApplicationConsumers(Compilation compilation)
	{
		return FindConsumers(compilation, RepositoryFiles.SourcePrefix)
			.Concat(RepositoryFiles
				.EnumerateProjectMarkup()
				.SelectMany(x => MarkupResolveReader.FindConsumers(compilation, x.Document)));
	}

	/// <summary>
	/// Finds the consumers in the C# files under the path, every file by default.
	/// </summary>
	public static IEnumerable<ServiceConsumer> FindConsumers(Compilation compilation, string pathPrefix = "")
	{
		return compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateConsumers(compilation.GetSemanticModel(tree)));
	}

	/// <summary>
	/// Finds the types that the constructors of the libraries take whose methods make the registrations: such a library
	/// may take a service that no code names.
	/// </summary>
	public static IEnumerable<ITypeSymbol> FindLibraryServices(IEnumerable<ServiceRegistration> registrations)
	{
		return registrations
			.Select(static x => x.Library)
			.OfType<IAssemblySymbol>()
			.Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default)
			.SelectMany(static x => EnumerateTypes(x.GlobalNamespace))
			.SelectMany(static x => x.InstanceConstructors)
			.SelectMany(static x => x.Parameters)
			.Select(static x => Unwrap(x.Type))
			.Distinct<ITypeSymbol>(SymbolEqualityComparer.Default);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the consumers in the tree of a semantic model.
	/// </summary>
	private static IEnumerable<ServiceConsumer> EnumerateConsumers(SemanticModel model)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.SelectMany(node => node switch
			{
				ConstructorDeclarationSyntax constructor => ReadConstructor(model, constructor),
				GenericNameSyntax name => ReadRequest(model, name),
				_ => []
			});
	}

	/// <summary>
	/// Enumerates the types of a namespace and of the namespaces inside it, nested types left out.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateTypes(INamespaceSymbol space)
	{
		return space
			.GetTypeMembers()
			.Concat(space.GetNamespaceMembers().SelectMany(EnumerateTypes));
	}

	/// <summary>
	/// Reads the services that the parameters of a constructor take.
	/// </summary>
	private static IEnumerable<ServiceConsumer> ReadConstructor(SemanticModel model, ConstructorDeclarationSyntax constructor)
	{
		return model
			.GetDeclaredSymbol(constructor)!
			.Parameters
			.Select(ReadParameter);
	}

	/// <summary>
	/// Reads the service that a parameter of a constructor takes.
	/// </summary>
	private static ServiceConsumer ReadParameter(IParameterSymbol parameter)
	{
		AttributeData? key = parameter
			.GetAttributes()
			.FirstOrDefault(static x => x.AttributeClass?.Name == nameof(FromKeyedServicesAttribute));

		return new()
		{
			Holder = parameter.ContainingType,
			IsKeyed = key is not null,
			Key = key?.ConstructorArguments.FirstOrDefault().Value,
			Location = parameter.Locations[0],
			Service = Unwrap(parameter.Type)
		};
	}

	/// <summary>
	/// Reads the service that a name requests from a service provider, called or taken as a delegate; none for the name of
	/// another member.
	/// </summary>
	private static IEnumerable<ServiceConsumer> ReadRequest(SemanticModel model, GenericNameSyntax name)
	{
		bool isKeyed = KeyedRequestNames.Contains(name.Identifier.ValueText);

		if ((!isKeyed && !RequestNames.Contains(name.Identifier.ValueText))
			|| model.GetTypeInfo(name.TypeArgumentList.Arguments[0]).Type is not { } type)
		{
			yield break;
		}

		ExpressionSyntax? key = isKeyed && name.Parent?.Parent is InvocationExpressionSyntax call
			? call.ArgumentList.Arguments[^1].Expression
			: null;

		yield return new()
		{
			Holder = EnclosingTypeReader.Find(model, name),
			IsKeyed = isKeyed,
			Key = key is null ? null : model.GetConstantValue(key).Value,
			Location = name.GetLocation(),
			Service = Unwrap(type)
		};
	}

	/// <summary>
	/// Takes a service out of the wrapper it comes in; a type that is no wrapper is the service itself.
	/// </summary>
	private static ITypeSymbol Unwrap(ITypeSymbol type)
	{
		return type is INamedTypeSymbol { TypeArguments: [{ } service] } && Wrappers.Contains(type.Name) ? service : type;
	}
	#endregion
}
