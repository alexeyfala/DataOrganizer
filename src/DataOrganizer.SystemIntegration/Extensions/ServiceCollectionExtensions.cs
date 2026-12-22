using DataOrganizer.Security.Extensions;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Services;
using Microsoft.Extensions.DependencyInjection;
using SharpHook;
using System;

namespace DataOrganizer.SystemIntegration.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers the services of the <c>DataOrganizer.SystemIntegration</c> project.
	/// </summary>
	public static IServiceCollection AddSystemIntegrationServices(this IServiceCollection services)
	{
		services.AddTransient<IClipboardClearRetry, ClipboardClearRetry>();
		services.AddTransient<IClipboardHistoryUnlocker, ClipboardHistoryUnlocker>();
		services.AddTransient<IClipboardTextWriter, ClipboardTextWriter>();
		services.AddTransient<IContentCopier, ContentCopier>();
		services.AddTransient<IExecutionSandbox, ExecutionSandbox>();
		services.AddTransient<IFileChangeTracker, FileChangeTracker>();
		services.AddTransient<IFileExecutionScenario, FileExecutionScenario>();
		services.AddTransient<IFileHotkeyEditor, FileHotkeyEditor>();
		services.AddTransient<IFileLockChecker, FileLockChecker>();
		services.AddTransient<IFileTextCopier, FileTextCopier>();
		services.AddTransient<IHotkeyContentCopier, HotkeyContentCopier>();
		services.AddTransient<IHotkeysEditingScenario, HotkeysEditingScenario>();
		services.AddTransient<IOpenFilesCloser, OpenFilesCloser>();
		services.AddTransient<ISandboxPaths, ExecutionSandbox>();
		services.AddTransient<IUnreadableHotkeysFinder, UnreadableHotkeysFinder>();

		AddPlatformServices(services);

		services.AddKeyedSessionKeyStore(ClipboardLogStore.SessionKeyStoreKey);

		services.AddLazySingleton<IKeyboardInputHook, KeyboardInputHook>();

		services.AddSingleton<IClipboardAutoClear, ClipboardAutoClear>();
		services.AddSingleton<IClipboardGate, ClipboardGate>();
		services.AddSingleton<IClipboardHistory, ClipboardHistory>();
		services.AddSingleton<IClipboardLogMerger>(static x => x.GetRequiredService<ClipboardLogService>());
		services.AddSingleton<IClipboardLogPersistenceCoordinator>(static x => x.GetRequiredService<ClipboardLogPersistenceCoordinator>());
		services.AddSingleton<IClipboardLogRunner>(static x => x.GetRequiredService<ClipboardLogService>());
		services.AddSingleton<IClipboardLogService>(static x => x.GetRequiredService<ClipboardLogService>());
		services.AddSingleton<IClipboardLogSessionState, ClipboardLogSessionState>();
		services.AddSingleton<IClipboardLogStore, ClipboardLogStore>();
		services.AddSingleton<IClipboardLogUnlock>(static x => x.GetRequiredService<ClipboardLogPersistenceCoordinator>());
		services.AddSingleton<ICopyHistory>(static x => x.GetRequiredService<CopyHistory>());
		services.AddSingleton<ICopyHistoryCleaner>(static x => x.GetRequiredService<CopyHistory>());
		services.AddSingleton<ICopyHistoryRecorder>(static x => x.GetRequiredService<CopyHistory>());
		services.AddSingleton<ICopyHistoryStore>(static x => x.GetRequiredService<CopyHistory>());
		services.AddSingleton<IExecutingFiles>(static x => x.GetRequiredService<ExecutingFiles>());
		services.AddSingleton<IExecutionEngine, ExecutionEngine>();
		services.AddSingleton<IFileExecutor>(static x => x.GetRequiredService<ExecutingFiles>());
		services.AddSingleton<IGlobalHook>(static _ => new SimpleGlobalHook());
		services.AddSingleton<IGlobalHookControl>(static x => x.GetRequiredService<GlobalHookRunner>());
		services.AddSingleton<IGlobalHookRunner>(static x => x.GetRequiredService<GlobalHookRunner>());
		services.AddSingleton<ClipboardLogPersistenceCoordinator>();
		services.AddSingleton<ClipboardLogService>();
		services.AddSingleton<CopyHistory>();
		services.AddSingleton<ExecutingFiles>();
		services.AddSingleton<GlobalHookRunner>();

		return services;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Registers the services whose implementation depends on the operating system in use.
	/// </summary>
	private static void AddPlatformServices(IServiceCollection services)
	{
		if (OperatingSystem.IsWindows())
		{
			services.AddTransient<IAppInfoFactory, WindowsAppInfoFactory>();
			services.AddTransient<IAppPicker, WindowsAppPicker>();
			services.AddTransient<IAppResolver, WindowsAppResolver>();
			services.AddTransient<IExecutingFileHolderFinder, WindowsExecutingFileHolderFinder>();
			services.AddTransient<IFileAssociationService, FileAssociationService>();

			return;
		}

		services.AddTransient<IAppInfoFactory, UnsupportedAppInfoFactory>();
		services.AddTransient<IAppResolver, SystemAppResolver>();
		services.AddTransient<IExecutingFileHolderFinder, UnsupportedExecutingFileHolderFinder>();
	}
	#endregion
}
