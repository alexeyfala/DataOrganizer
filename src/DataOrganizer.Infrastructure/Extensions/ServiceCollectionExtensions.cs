using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Services;
using DataOrganizer.Infrastructure.AppUpdates.Interfaces;
using DataOrganizer.Infrastructure.AppUpdates.Services;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Services;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Services;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Services;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Shared.Common;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;

namespace DataOrganizer.Infrastructure.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers the services of the <c>DataOrganizer.Infrastructure</c> project.
	/// </summary>
	/// <remarks>
	/// The options of the command line are read from <paramref name="args" />.
	/// </remarks>
	public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, string[] args)
	{
		services.AddTransient<IAppVersionProvider, AppVersionProvider>();
		services.AddTransient<IBackedUpWriter, BackedUpWriter>();
		services.AddTransient<IBuildInfo, BuildInfo>();
		services.AddTransient<IDirectoryAccessor, DirectoryAccessor>();
		services.AddTransient<IJsonFileStore, JsonFileStore>();
		services.AddTransient<IProcessTerminator, ProcessTerminator>();
		services.AddTransient<ITaskExceptionHandler, TaskExceptionHandler>();
		services.AddTransient<IUpdateCheckService, UpdateCheckService>();
		services.AddTransient<IUpdateNotifier, UpdateNotifier>();
		services.AddTransient<IUpdatePrompt, UpdatePromptRelay>();
		services.AddTransient<IWindowSettingsStore, WindowSettingsStore>();

		AddExplorerManager(services);

		services.AddSingleton<IAppEnvironment, AppEnvironment>();
		services.AddSingleton<IAppSettingsStore>(static x => x.GetRequiredService<AppSettingsStore>());
		services.AddSingleton<IAppSettingsWriter>(static x => x.GetRequiredService<AppSettingsStore>());
		services.AddSingleton<IAppUptime, AppUptime>();
		services.AddSingleton<ICommandLineOptions>(_ => new CommandLineOptions(args));
		services.AddSingleton<IConsoleLog, ConsoleLog>();
		services.AddSingleton<IDbFailureReporter, DbFailureReporter>();
		services.AddSingleton<IGlobalExceptionHandler, GlobalExceptionHandler>();
		services.AddSingleton<IInstanceRegistry, InstanceRegistry>();
		services.AddSingleton<INotificationService, NotificationService>();
		services.AddSingleton<ISettingsCloseGuard>(static x => x.GetRequiredService<SettingsSession>());
		services.AddSingleton<ISettingsCommit>(static x => x.GetRequiredService<SettingsSession>());
		services.AddSingleton<ISettingsDraft>(static x => x.GetRequiredService<SettingsSession>());
		services.AddSingleton<ISettingsSessionState, SettingsSessionState>();
		services.AddSingleton<IToastNotifier>(static x => x.GetRequiredService<INotificationService>());
		services.AddSingleton<AppSettingsStore>();
		services.AddSingleton<SettingsSession>();

		services.AddHttpClient(UpdateCheckService.HttpClientName, ConfigureGitHubHttpClient);

		return services;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Registers the <see cref="IExplorerManager" /> of the operating system in use.
	/// </summary>
	private static void AddExplorerManager(IServiceCollection services)
	{
		if (OperatingSystem.IsWindows())
		{
			services.AddTransient<IExplorerManager, WindowsExplorerManager>();

			return;
		}

		if (OperatingSystem.IsLinux())
		{
			services.AddTransient<IExplorerManager, LinuxExplorerManager>();

			return;
		}

		services.AddTransient<IExplorerManager, MacOSExplorerManager>();
	}

	/// <summary>
	/// Configures the <see cref="HttpClient" /> used to query the GitHub releases API.
	/// </summary>
	private static void ConfigureGitHubHttpClient(HttpClient client)
	{
		client.Timeout = TimeSpan.FromSeconds(10.0);

		// GitHub requires a User-Agent; Accept and the API version pin the response format.
		client
			.DefaultRequestHeaders
			.UserAgent
			.ParseAdd($"{AppInfo.AppName}/{AppInfo.AppVersion}");

		client
			.DefaultRequestHeaders
			.Accept
			.ParseAdd("application/vnd.github+json");

		client
			.DefaultRequestHeaders
			.Add("X-GitHub-Api-Version", "2022-11-28");
	}
	#endregion
}
