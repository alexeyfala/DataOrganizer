using AwesomeAssertions;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.TestSupport.Models;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;

namespace DataOrganizer.Hierarchy.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddHierarchyServices" />: the mapper of the application knows the entity
	/// rules, whichever service resolves it first.
	/// </summary>
	[Test]
	public void AddHierarchyServices_Gives_A_Mapper_With_The_Entity_Rules()
	{
		// Arrange
		FileEntity file = EntityFactory.CreateFile();

		ServiceCollection services = [];

		services.AddHierarchyServices();

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		ExplorerItemDtoBase result = provider
			.GetRequiredService<IMapper>()
			.Map<ExplorerItemBase, ExplorerItemDtoBase>(file);

		// Assert
		result
			.Should()
			.BeOfType<FileDto>();
	}
	#endregion
}
