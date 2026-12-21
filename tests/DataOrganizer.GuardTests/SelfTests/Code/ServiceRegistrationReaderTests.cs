using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="ServiceRegistrationReader" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceRegistrationReaderTests
{
	#region Data
	/// <summary>
	/// Libraries of the service collection and of the service provider, which the samples register services with.
	/// </summary>
	private static readonly MetadataReference[] ServiceLibraries =
	[
		MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(IServiceProvider).Assembly.Location)
	];
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ServiceRegistrationReader.FindRegistrations" />: only the calls on the service collection or on a type
	/// that implements it are found, each with its place and the type around it.
	/// </summary>
	[Test]
	public void FindRegistrations_Finds_Only_The_Calls_On_A_Service_Collection()
	{
		// Arrange
		MarkedSource source = SourceMarkup.Parse(
			"""
			using Microsoft.Extensions.DependencyInjection;
			using System;

			class A { }

			class Other
			{
				public void AddSingleton<T>() { }
			}

			class C
			{
				void M(ServiceCollection services, Other other, IServiceProvider provider)
				{
					Action register = () => [|services.AddSingleton<A>()|];

					other.AddSingleton<A>();

					provider.GetService(typeof(A));
				}
			}
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(source, references: ServiceLibraries);

		// Act
		ServiceRegistration[] found = [.. ServiceRegistrationReader.FindRegistrations(compilation)];

		// Assert
		found.Select(static x => x.Location.SourceSpan)
			.Should()
			.Equal(source.Spans);

		found.Select(static x => x.Holder?.Name)
			.Should()
			.Equal("C");
	}

	/// <summary>
	/// <see cref="ServiceRegistrationReader.FindRegistrations" />: a class declared in the code is found once, whether
	/// the call names it as a type argument, gives it as a value or gets it from what a factory or a method returns.
	/// </summary>
	[TestCase("services.AddTransient<IA, A>();")]
	[TestCase("services.AddSingleton(new A());")]
	[TestCase("services.AddSingleton<IA>(A.Instance);")]
	[TestCase("services.AddSingleton<IA>(_ => new A());")]
	[TestCase("services.AddSingleton<IA>(x => x.GetRequiredService<A>());")]
	[TestCase("services.AddSingleton<IA>(_ => { return new A(); });")]
	[TestCase("services.AddSingleton<IA>(A.Create);")]
	public void FindRegistrations_Finds_The_Class_A_Call_Registers(string registration)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(registration)),
			references: ServiceLibraries);

		// Act
		ServiceRegistration[] found = [.. ServiceRegistrationReader.FindRegistrations(compilation)];

		// Assert
		found.SelectMany(static x => x.Classes).Select(static x => x.Name)
			.Should()
			.Equal("A");
	}

	/// <summary>
	/// <see cref="ServiceRegistrationReader.FindRegistrations" />: what a call names besides the classes of the code it
	/// registers is left out: interfaces, types from outside the code, keys and the services a factory only uses.
	/// </summary>
	[TestCase("services.AddSingleton<IA>(x => x.GetRequiredService<IA>());")]
	[TestCase("services.AddSingleton(TimeProvider.System);")]
	[TestCase("services.AddKeyedSingleton<IA>(K.Key, (x, _) => x.GetRequiredService<IA>());")]
	[TestCase("services.AddSingleton<IA>(x => { x.GetRequiredService<A>(); return x.GetRequiredService<IA>(); });")]
	public void FindRegistrations_Leaves_Out_What_Is_Not_A_Registered_Class(string registration)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(registration)),
			references: ServiceLibraries);

		// Act
		ServiceRegistration[] found = [.. ServiceRegistrationReader.FindRegistrations(compilation)];

		// Assert
		found.Select(static x => x.Classes.Count)
			.Should()
			.Equal(0);
	}

	/// <summary>
	/// <see cref="ServiceRegistrationReader.FindRegistrations" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindRegistrations_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample("services.AddTransient<IA, A>();")),
			filePath: filePath,
			references: ServiceLibraries);

		// Act
		ServiceRegistration[] found = [.. ServiceRegistrationReader.FindRegistrations(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a sample whose class <c>C</c> makes one call on a service collection, next to a class <c>A</c>, its
	/// interface <c>IA</c> and a class <c>K</c> with a key.
	/// </summary>
	private static string CreateSample(string registration)
	{
		return $$"""
			using Microsoft.Extensions.DependencyInjection;
			using System;

			interface IA { }

			class A : IA
			{
				public static A Instance { get; } = new();

				public static A Create(IServiceProvider provider) => new();
			}

			static class K
			{
				public const string Key = "k";
			}

			class C
			{
				void M(IServiceCollection services)
				{
					{{registration}}
				}
			}
			""";
	}
	#endregion
}
