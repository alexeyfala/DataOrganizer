using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the registrations of services: each project registers its own classes and the services of libraries that it
/// alone takes, in one method named after the project.
/// </summary>
[Guard]
[TestFixture]
internal sealed class ServiceRegistrationTests
{
	#region Data
	/// <summary>
	/// Name of the class, under the namespace of a project, whose method registers the services of the project.
	/// </summary>
	private const string ExtensionsClassName = "Extensions.ServiceCollectionExtensions";

	/// <summary>
	/// Start of the name of the method that registers the services of a project.
	/// </summary>
	private const string MethodNamePrefix = "Add";

	/// <summary>
	/// End of the name of the method that registers the services of a project.
	/// </summary>
	private const string MethodNameSuffix = "Services";

	/// <summary>
	/// Start of the names of the projects of the application, which the name of the method of a project leaves out.
	/// </summary>
	private const string ProjectNamePrefix = "DataOrganizer.";
	#endregion

	#region Methods
	/// <summary>
	/// A service whose type comes from a library is registered by the project that takes it when no other project does;
	/// one that several projects take, or only its library, may be registered by any.
	/// </summary>
	[Test]
	public void Library_Services_Of_One_Project_Are_Registered_By_It()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		ServiceRegistration[] registrations =
		[
			.. ServiceRegistrationReader
				.FindRegistrations(compilation, RepositoryFiles.SourcePrefix)
				.Where(static x => x.Service?.Locations.All(static location => location.IsInMetadata) == true)
		];

		// Act
		ILookup<ITypeSymbol, string> takers = ServiceConsumerReader
			.FindApplicationConsumers(compilation)
			.ToLookup<ServiceConsumer, ITypeSymbol, string>(
				static x => x.Service,
				GetProject,
				SymbolEqualityComparer.Default);

		string[] misplaced =
		[
			.. registrations
				.Where(x => takers[x.Service!].Distinct().ToArray() is [{ } taker] && taker != GetProject(x))
				.Select(x => SymbolDescription.Describe(x.Location, $"registers {x.Service!.Name}, which only {takers[x.Service!].First()} takes"))
		];

		// Assert
		registrations
			.Should()
			.NotBeEmpty();

		misplaced
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A project other than the application registers services only in its <c>Extensions.ServiceCollectionExtensions</c>,
	/// which has a public <c>Add&lt;Project&gt;Services</c>; no other public method takes such a name.
	/// </summary>
	[Test]
	public void Projects_Register_Services_In_One_Method_By_The_Template()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		ServiceRegistration[] registrations =
		[
			.. ServiceRegistrationReader
				.FindRegistrations(compilation, RepositoryFiles.SourcePrefix)
				.Where(static x => GetProject(x) != RepositoryFiles.ProjectFolder)
		];

		string[] projects = [.. registrations.Select(GetProject).Distinct(StringComparer.Ordinal)];

		// Act
		string[] violations =
		[
			.. registrations
				.Where(static x => x.Holder?.ToDisplayString() != GetClassName(GetProject(x)))
				.Select(static x => SymbolDescription.Describe(x.Location, $"registers outside {GetClassName(GetProject(x))}")),
			.. projects
				.Where(x => FindMethod(compilation, x) is null)
				.Select(static x => $"{GetClassName(x)} has no public {GetMethodName(x)}"),
			.. EnumerateMisnamedMethods(compilation)
		];

		// Assert
		projects
			.Should()
			.NotBeEmpty();

		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A registration of services names as the values it registers only the classes of its own project; interfaces,
	/// types from outside the code and keys do not count.
	/// </summary>
	[Test]
	public void Registrations_Name_Only_Implementations_Of_Their_Project()
	{
		// Arrange
		ServiceRegistration[] registrations =
		[
			.. ServiceRegistrationReader.FindRegistrations(SourceCompilation.Get(), RepositoryFiles.SourcePrefix)
		];

		// Act
		string[] foreign =
		[
			.. registrations.SelectMany(static registration => registration
				.Classes
				.Where(x => GetProject(x) != GetProject(registration))
				.Select(x => SymbolDescription.Describe(registration.Location, $"registers {x.Name} of {GetProject(x)}")))
		];

		// Assert
		registrations
			.Should()
			.NotBeEmpty();

		foreign
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the public extension methods of the service collection whose names take the form of the method of a
	/// project but name another project than theirs.
	/// </summary>
	private static IEnumerable<string> EnumerateMisnamedMethods(Compilation compilation)
	{
		return DeclaredTypeReader
			.FindTypes(compilation, RepositoryFiles.SourcePrefix)
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(static x => IsRegistrationMethod(x)
				&& x.Name.StartsWith(MethodNamePrefix, StringComparison.Ordinal)
				&& x.Name.EndsWith(MethodNameSuffix, StringComparison.Ordinal)
				&& x.Name != GetMethodName(GetProject(x)))
			.Select(static x => SymbolDescription.Describe(x, $"{x.Name} is not {GetMethodName(GetProject(x))}"));
	}

	/// <summary>
	/// Finds the public method that registers the services of a project in its class of extensions of the service
	/// collection; <see langword="null" /> when there is none.
	/// </summary>
	private static IMethodSymbol? FindMethod(Compilation compilation, string project)
	{
		return compilation
			.GetTypeByMetadataName(GetClassName(project))?
			.GetMembers(GetMethodName(project))
			.OfType<IMethodSymbol>()
			.FirstOrDefault(IsRegistrationMethod);
	}

	/// <summary>
	/// Gets the full name of the class of a project whose method registers the services of the project.
	/// </summary>
	private static string GetClassName(string project) => $"{project}.{ExtensionsClassName}";

	/// <summary>
	/// Gets the name of the method that registers the services of a project.
	/// </summary>
	private static string GetMethodName(string project)
	{
		string name = project.Replace(
			ProjectNamePrefix,
			string.Empty,
			StringComparison.Ordinal);

		return $"{MethodNamePrefix}{name}{MethodNameSuffix}";
	}

	/// <summary>
	/// Gets the project whose code declares a symbol.
	/// </summary>
	private static string GetProject(ISymbol symbol)
	{
		return SolutionProjects.GetName(symbol.Locations[0].SourceTree!.FilePath);
	}

	/// <summary>
	/// Gets the project whose code or markup takes a service.
	/// </summary>
	private static string GetProject(ServiceConsumer consumer)
	{
		return consumer.Location is { } location
			? SolutionProjects.GetName(location.SourceTree!.FilePath)
			: RepositoryFiles.ProjectFolder;
	}

	/// <summary>
	/// Gets the project whose code makes a call on a service collection.
	/// </summary>
	private static string GetProject(ServiceRegistration registration)
	{
		return SolutionProjects.GetName(registration.Location.SourceTree!.FilePath);
	}

	/// <summary>
	/// Tells whether a method is a public extension method of the service collection.
	/// </summary>
	private static bool IsRegistrationMethod(IMethodSymbol method)
	{
		return method is { IsExtensionMethod: true, DeclaredAccessibility: Accessibility.Public }
			&& method.Parameters[0].Type.Name == nameof(IServiceCollection);
	}
	#endregion
}
