using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Workflows.Extensions;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using DataOrganizer.Workflows.HierarchyExchange.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace DataOrganizer.Workflows.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddWorkflowsServices" />: the exchange formats are registered in the order
	/// the file picker lists them.
	/// </summary>
	[Test]
	public void AddWorkflowsServices_Registers_The_Exchange_Formats_In_The_Order_Of_The_File_Picker()
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		services.AddWorkflowsServices();

		// Assert
		services.Where(static x => x.ServiceType == typeof(IExchangeFormat)).Select(static x => x.ImplementationType)
			.Should()
			.Equal(typeof(JsonExchangeFormat), typeof(XmlExchangeFormat), typeof(SqliteExchangeFormat));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddWorkflowsServices" />: the tree with its expanded and selected objects,
	/// the editor tabs and the read-only mode live in one work session for the whole application, so every main window
	/// sees the same.
	/// </summary>
	[Test]
	public void AddWorkflowsServices_Shares_One_Work_Session()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddWorkflowsServices();

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<ISessionEditorTabs>(),
			provider.GetRequiredService<ISessionHierarchy>(),
			provider.GetRequiredService<ISessionReadOnlyMode>(),
			provider.GetRequiredService<ISessionTreeState>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}
	#endregion
}
