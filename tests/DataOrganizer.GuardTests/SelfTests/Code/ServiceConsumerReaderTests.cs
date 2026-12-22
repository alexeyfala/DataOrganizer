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
/// Tests of <see cref="ServiceConsumerReader" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceConsumerReaderTests
{
	#region Data
	/// <summary>
	/// Libraries of the service provider and of its extensions, which the samples take services with.
	/// </summary>
	private static readonly MetadataReference[] ServiceLibraries =
	[
		MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(IServiceProvider).Assembly.Location)
	];
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ServiceConsumerReader.FindConsumers" />: a parameter of a constructor and a request to a service provider
	/// take a service, out of its wrapper when it comes in one; another generic type is a service itself.
	/// </summary>
	[TestCase("C(IA a) { }", "IA")]
	[TestCase("C(Lazy<IA> a) { }", "IA")]
	[TestCase("C(Func<IA> a) { }", "IA")]
	[TestCase("C(IEnumerable<IA> a) { }", "IA")]
	[TestCase("C(List<IA> a) { }", "List")]
	[TestCase("void M(IServiceProvider p) => p.GetService<IA>();", "IA")]
	[TestCase("void M(IServiceProvider p) => p.GetRequiredService<IA>();", "IA")]
	[TestCase("void M(IServiceProvider p) => p.GetServices<IA>();", "IA")]
	[TestCase("void M(IServiceProvider p) => p.GetRequiredService<Lazy<IA>>();", "IA")]
	[TestCase("Func<IA> M(IServiceProvider p) => p.GetRequiredService<IA>;", "IA")]
	public void FindConsumers_Finds_The_Services_The_Code_Takes(string member, string expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(member)),
			references: ServiceLibraries);

		// Act
		ServiceConsumer[] found = [.. ServiceConsumerReader.FindConsumers(compilation)];

		// Assert
		found.Select(static x => x.Service.Name)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="ServiceConsumerReader.FindConsumers" />: a parameter of a method, another generic method and a request
	/// without a type argument take no service.
	/// </summary>
	[TestCase("void M(IA a) { }")]
	[TestCase("void M<T>() => M<IA>();")]
	[TestCase("void M(IServiceProvider p, Type t) => p.GetService(t);")]
	public void FindConsumers_Leaves_Out_What_Takes_No_Service(string member)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(member)),
			references: ServiceLibraries);

		// Act
		ServiceConsumer[] found = [.. ServiceConsumerReader.FindConsumers(compilation)];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="ServiceConsumerReader.FindConsumers" />: a service taken under a key comes with the key when it is a
	/// constant.
	/// </summary>
	[TestCase("C(IA a) { }", false, null)]
	[TestCase("C([FromKeyedServices(\"k\")] IA a) { }", true, "k")]
	[TestCase("void M(IServiceProvider p) => p.GetRequiredService<IA>();", false, null)]
	[TestCase("void M(IServiceProvider p) => p.GetRequiredKeyedService<IA>(\"k\");", true, "k")]
	[TestCase("void M(IServiceProvider p) => p.GetKeyedService<IA>(\"k\");", true, "k")]
	[TestCase("void M(IServiceProvider p) => p.GetKeyedServices<IA>(\"k\");", true, "k")]
	[TestCase("void M(IServiceProvider p, string k) => p.GetRequiredKeyedService<IA>(k);", true, null)]
	public void FindConsumers_Reads_The_Key(
		string member,
		bool isKeyed,
		string? key)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(member)),
			references: ServiceLibraries);

		// Act
		ServiceConsumer found = ServiceConsumerReader
			.FindConsumers(compilation)
			.Single();

		// Assert
		found.IsKeyed
			.Should()
			.Be(isKeyed);

		found.Key
			.Should()
			.Be(key);
	}

	/// <summary>
	/// <see cref="ServiceConsumerReader.FindConsumers" />: a consumer comes with its place and the type around it.
	/// </summary>
	[TestCase("C(IA [|a|]) { }")]
	[TestCase("void M(IServiceProvider p) => p.[|GetRequiredService<IA>|]();")]
	public void FindConsumers_Reads_The_Place(string member)
	{
		// Arrange
		MarkedSource source = SourceMarkup.Parse(CreateSample(member));

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(source, references: ServiceLibraries);

		// Act
		ServiceConsumer found = ServiceConsumerReader
			.FindConsumers(compilation)
			.Single();

		// Assert
		found.Location!.SourceSpan
			.Should()
			.Be(source.Spans[0]);

		found.Holder!.Name
			.Should()
			.Be("C");
	}

	/// <summary>
	/// <see cref="ServiceConsumerReader.FindConsumers" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindConsumers_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample("C(IA a) { }")),
			filePath: filePath,
			references: ServiceLibraries);

		// Act
		ServiceConsumer[] found = [.. ServiceConsumerReader.FindConsumers(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="ServiceConsumerReader.FindLibraryServices" />: the types that the constructors of the library take are
	/// found, out of their wrappers; a registration by a method of the code gives none.
	/// </summary>
	[Test]
	public void FindLibraryServices_Finds_What_The_Constructors_Of_The_Library_Take()
	{
		// Arrange
		CSharpCompilation library = CompilationFactory.CreateCompilation(SourceMarkup.Parse(
			"""
			interface IA { }

			interface IB { }

			namespace N
			{
				class L
				{
					L(IA a, System.Lazy<IB> b) { }
				}
			}
			"""));

		ServiceRegistration[] registrations = [CreateRegistration(library.Assembly), CreateRegistration(library: null)];

		// Act
		ITypeSymbol[] found = [.. ServiceConsumerReader.FindLibraryServices(registrations)];

		// Assert
		found.Select(static x => x.Name)
			.Should()
			.Equal("IA", "IB");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a registration made by a method of a library.
	/// </summary>
	private static ServiceRegistration CreateRegistration(IAssemblySymbol? library)
	{
		return new()
		{
			Classes = [],
			Holder = null,
			IsKeyed = false,
			Key = null,
			Library = library,
			Location = Location.None,
			Service = null
		};
	}

	/// <summary>
	/// Creates a sample whose class <c>C</c> has one member, next to an interface <c>IA</c>.
	/// </summary>
	private static string CreateSample(string member)
	{
		return $$"""
			using Microsoft.Extensions.DependencyInjection;
			using System;
			using System.Collections.Generic;

			interface IA { }

			class C
			{
				{{member}}
			}
			""";
	}
	#endregion
}
