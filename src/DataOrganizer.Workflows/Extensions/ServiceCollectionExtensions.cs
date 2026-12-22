using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.Workflows.AppLifecycle.Interfaces;
using DataOrganizer.Workflows.AppLifecycle.Services;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using DataOrganizer.Workflows.HierarchyExchange.Services;
using DataOrganizer.Workflows.HierarchyScenarios.Interfaces;
using DataOrganizer.Workflows.HierarchyScenarios.Services;
using DataOrganizer.Workflows.SampleSeeding.Interfaces;
using DataOrganizer.Workflows.SampleSeeding.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DataOrganizer.Workflows.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers the services of the <c>DataOrganizer.Workflows</c> project.
	/// </summary>
	public static IServiceCollection AddWorkflowsServices(this IServiceCollection services)
	{
		services.AddTransient<IAutoLockControl, BackgroundServices>();
		services.AddTransient<IBackgroundServices, BackgroundServices>();
		services.AddTransient<IClipboardLogSeeder, ClipboardLogSeeder>();
		services.AddTransient<IDataExporter, DataExporter>();
		services.AddTransient<IDataImporter, DataImporter>();
		services.AddTransient<IDeletionScenario, DeletionScenario>();
		// The file picker lists the exchange formats in this order.
		services.AddTransient<IExchangeFormat, JsonExchangeFormat>();
		services.AddTransient<IExchangeFormat, XmlExchangeFormat>();
		services.AddTransient<IExchangeFormat, SqliteExchangeFormat>();
		services.AddTransient<IHotkeyTrackingControl, BackgroundServices>();
		services.AddTransient<IImportScenario, ImportScenario>();
		services.AddTransient<IProtectionScenarios, ProtectionScenarios>();
		services.AddTransient<ISampleSeeder, SampleSeeder>();
		services.AddTransient<ISeedingScenarios, SeedingScenarios>();
		services.AddTransient<ISettingsApplier, BackgroundServices>();
		services.AddTransient<IStartupDataLoader, StartupDataLoader>();
		services.AddTransient<IStartupInfoLogger, StartupInfoLogger>();
		services.AddTransient<IXmlSerializer, SystemXmlSerializer>();

		services.AddSingleton<IAppController, AppController>();
		services.AddSingleton<ISessionEditorTabs>(static x => x.GetRequiredService<WorkSession>());
		services.AddSingleton<ISessionHierarchy>(static x => x.GetRequiredService<WorkSession>());
		services.AddSingleton<ISessionMultipleSelection>(static x => x.GetRequiredService<WorkSession>());
		services.AddSingleton<ISessionReadOnlyMode>(static x => x.GetRequiredService<WorkSession>());
		services.AddSingleton<ISessionTreeState>(static x => x.GetRequiredService<WorkSession>());
		services.AddSingleton<WorkSession>();

		return services;
	}
	#endregion
}
