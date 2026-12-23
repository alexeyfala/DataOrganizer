using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace DataOrganizer.Documents.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddDocumentsServices" />: the splits of the editors have one store for the
	/// whole application, so a file opened again gets its split back.
	/// </summary>
	[Test]
	public void AddDocumentsServices_Shares_One_Store_Of_Editor_Splits()
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		services.AddDocumentsServices();

		// Assert
		services
			.Should()
			.ContainSingle(x => x.ServiceType == typeof(IEditorSplitStore))
			.Which
			.Lifetime
			.Should()
			.Be(ServiceLifetime.Singleton);
	}
	#endregion
}
