using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the registrations of services against having no consumer in the application.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnusedServiceRegistrationTests
{
	#region Methods
	/// <summary>
	/// A registered service is taken outside its own classes: by a constructor, by a request to the service provider, by
	/// the markup or by the library that a registration calls; one registered under a key, under that key. The tests do
	/// not count.
	/// </summary>
	[Test]
	public void Registered_Services_Are_Taken()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		ServiceRegistration[] registrations =
		[
			.. ServiceRegistrationReader.FindRegistrations(compilation, RepositoryFiles.SourcePrefix)
		];

		// Act
		ServiceConsumer[] consumers = [.. ServiceConsumerReader.FindApplicationConsumers(compilation)];

		HashSet<ITypeSymbol> takenByLibraries =
		[
			with(SymbolEqualityComparer.Default),
			.. ServiceConsumerReader.FindLibraryServices(registrations)
		];

		string[] unused =
		[
			.. registrations
				.Where(x => x.Service is { } service
					&& !takenByLibraries.Contains(service)
					&& !consumers.Any(consumer => Takes(consumer, x)))
				.Select(static x => SymbolDescription.Describe(x.Location, $"registers {x.Service!.Name}, which nothing takes"))
		];

		// Assert
		registrations
			.Should()
			.NotBeEmpty();

		unused
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a consumer outside the classes of a registration takes its service under its key; a key that is no
	/// constant may be any.
	/// </summary>
	private static bool Takes(ServiceConsumer consumer, ServiceRegistration registration)
	{
		return SymbolEqualityComparer.Default.Equals(consumer.Service, registration.Service)
			&& consumer.IsKeyed == registration.IsKeyed
			&& (consumer.Key is null || registration.Key is null || Equals(consumer.Key, registration.Key))
			&& !registration.Classes.Any(x => EnclosingTypeReader.IsInside(consumer.Holder, x));
	}
	#endregion
}
