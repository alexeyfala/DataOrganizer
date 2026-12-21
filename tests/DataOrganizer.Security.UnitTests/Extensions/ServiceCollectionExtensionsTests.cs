using AwesomeAssertions;
using DataOrganizer.Security.Extensions;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Security.Services;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace DataOrganizer.Security.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Data
	/// <summary>
	/// Key the store of these tests is taken under.
	/// </summary>
	private const string StoreKey = "Clipboard";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddKeyedSessionKeyStore" />: the store under the key is one object of its
	/// own, apart from the store taken without a key.
	/// </summary>
	[Test]
	public void AddKeyedSessionKeyStore_Gives_A_Store_Of_Its_Own()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddSingleton(Substitute.For<IDekCipher>());

		services.AddSingleton(Substitute.For<ISessionDekWrapper>());

		services.AddSingleton<ISessionKeyStore, SessionKeyStore>();

		services.AddKeyedSessionKeyStore(StoreKey);

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		ISessionKeyStore result = provider.GetRequiredKeyedService<ISessionKeyStore>(StoreKey);

		// Assert
		result
			.Should()
			.BeSameAs(provider.GetRequiredKeyedService<ISessionKeyStore>(StoreKey));

		result
			.Should()
			.NotBeSameAs(provider.GetRequiredService<ISessionKeyStore>());
	}
	#endregion
}
