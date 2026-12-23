using AwesomeAssertions;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace DataOrganizer.Shared.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddLazySingleton{TService, TImplementation}" />: the lazy wrapper gives the
	/// singleton that the service itself resolves to.
	/// </summary>
	[Test]
	public void AddLazySingleton_Gives_The_Singleton_Through_The_Lazy_Wrapper()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddLazySingleton<IJsonSerializer, SystemTextJsonSerializer>();

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		IJsonSerializer result = provider
			.GetRequiredService<Lazy<IJsonSerializer>>()
			.Value;

		// Assert
		result
			.Should()
			.BeSameAs(provider.GetRequiredService<IJsonSerializer>());
	}
	#endregion
}
