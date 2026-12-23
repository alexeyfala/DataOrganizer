using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Extensions;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Extensions;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Infrastructure.AppInstance.Constants;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Diagnostics.Services;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Extensions;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.Notifications.Dto;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.WindowContracts.Interfaces;
using DataOrganizer.Security.Extensions;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Constants;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Extensions;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.UI.Interfaces;
using DataOrganizer.UI.Interfaces.Documents;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Services;
using DataOrganizer.UI.Services.Clipboard;
using DataOrganizer.UI.Services.Dialogs;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.Services.Notifications;
using DataOrganizer.UI.Services.Settings;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.Templates;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.Workflows.AppLifecycle.Interfaces;
using DataOrganizer.Workflows.Extensions;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Core;
using Serilog.Exceptions;
using Serilog.Sinks.FileEx;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;
using Testably.Abstractions;

namespace DataOrganizer.UI;

/// <inheritdoc />
public sealed class App : Application
{
	#region Properties
	/// <summary>
	/// Application-wide service provider for contexts that cannot use constructor injection. Set in
	/// <see cref="OnFrameworkInitializationCompleted" />.
	/// </summary>
	internal static IServiceProvider? Services { get; private set; }
	#endregion

	#region Methods
	/// <inheritdoc />
	public override void Initialize()
	{
		Bootstrap();

		AvaloniaXamlLoader.Load(this);
	}

	/// <inheritdoc />
	public override void OnFrameworkInitializationCompleted()
	{
		base.OnFrameworkInitializationCompleted();

		if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop || Services is not { } serviceProvider)
		{
			return;
		}

		desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

		// The theme reads Application.Styles, therefore it is applied only after the XAML tree is loaded.
		serviceProvider
			.GetRequiredService<IAppThemeService>()
			.ApplyFromSettings();

		DataTemplates.Add(serviceProvider.GetRequiredService<DocumentTabTemplate>());

		// The launch catches its own failures, so nothing is lost with the task.
		_ = serviceProvider
			.GetRequiredService<IAppController>()
			.LaunchAppAsync();
	}

	/// <summary>
	/// Fills <paramref name="services" /> with every service of the application.
	/// </summary>
	internal void RegisterServices(IServiceCollection services, string[] args)
	{
		#region Services

		services.AddSharedServices();

		services.AddDatabaseServices(GetDatabaseFilePath);

		services.AddInfrastructureServices(args);

		services.AddHierarchyServices();

		services.AddSecurityServices();

		services.AddDocumentsServices();

		services.AddSystemIntegrationServices();

		services.AddWorkflowsServices();

		#region Transients
		services.AddTransient<IAppPickerPrompt, DialogService>();
		services.AddTransient<IAppShutdown, DesktopAccessor>();
		services.AddTransient<IAppThemeService, AppThemeService>();
		services.AddTransient<IAutoLockSettings, AutoLockSettings>();
		services.AddTransient<IClipboardAccessor, ClipboardAccessor>();
		services.AddTransient<IConfirmationPrompt, DialogService>();
		services.AddTransient<IDialogCloser, DialogCloser>();
		services.AddTransient<IDialogHostFinder, DesktopAccessor>();
		services.AddTransient<IDialogHostCloser, DialogHostCloser>();
		services.AddTransient<IDialogService, DialogService>();
		services.AddTransient<IDispatcherAccessor, DispatcherAccessor>();
		services.AddTransient<IDocumentTextFactory, DocumentTextFactory>();
		services.AddTransient<IEmbeddedEditorFactory, EmbeddedEditorFactory>();
		services.AddTransient<IFileSystem, RealFileSystem>();
		services.AddTransient<IFileSystemPicker, FileSystemPicker>();
		services.AddTransient<IHotkeysPrompt, DialogService>();
		services.AddTransient<IImportModePrompt, DialogService>();
		services.AddTransient<ILogText, AvaloniaLogText>();
		services.AddTransient<IMainWindowActivator, ViewLauncher>();
		services.AddTransient<IMainWindowLauncher, ViewLauncher>();
		services.AddTransient<INoticeLauncher, ViewLauncher>();
		services.AddTransient<IPasswordPrompt, DialogService>();
		services.AddTransient<IPngPainter, PngPainter>();
		services.AddTransient<ISecondaryWindowCloser, ViewLauncher>();
		services.AddTransient<ISecondaryWindowLauncher, ViewLauncher>();
		services.AddTransient<IStorageAccessor, StorageAccessor>();
		services.AddTransient<ITextInputPrompt, DialogService>();
		services.AddTransient<IUiCultureService, UiCultureService>();
		services.AddTransient<IViewFactory, ViewFactory>();
		services.AddTransient<IViewModelFactory, ViewFactory>();
		services.AddTransient<IWindowCloser, DesktopAccessor>();
		services.AddTransient<IWindowFinder, DesktopAccessor>();
		#endregion

		#region View Locator
		services.AddSingleton<DocumentTabTemplate>();
		#endregion

		#region Singletons
		services.AddKeyedSingleton<IMessagePresenter<SnackbarContent>>(
			SnackbarHostIdentifiers.Main,
			static (x, key) => x.GetRequiredKeyedService<ISnackbarPresenter>(key));
		services.AddKeyedSingleton<IMessagePresenter<SnackbarContent>>(
			SnackbarHostIdentifiers.Notepad,
			static (x, key) => x.GetRequiredKeyedService<ISnackbarPresenter>(key));
		services.AddKeyedSingleton<ISnackbarPresenter, SnackbarPresenter>(SnackbarHostIdentifiers.Main);
		services.AddKeyedSingleton<ISnackbarPresenter, SnackbarPresenter>(SnackbarHostIdentifiers.Notepad);

		services.AddLazySingleton<IConsoleWindowHost, ConsoleWindowHost>();

		services.AddSingleton(TimeProvider.System);
		services.AddSingleton<Application>(this);
		services.AddSingleton<IAvaloniaClipboard, AvaloniaClipboard>();
		services.AddSingleton<IAvaloniaLogForwarder, AvaloniaLogForwarder>();
		services.AddSingleton<IDispatcher>(Dispatcher.UIThread);
		services.AddSingleton<ILogger>(ConfigureLogger);
		services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
		services.AddSingleton<ISyntaxRegistry>(static _ => SyntaxRegistry.Instance);
		services.AddSingleton<IToastPresenter, ToastPresenter>();
		#endregion

		#endregion

		#region ViewModels
		// The view factory builds view models and views without registrations; only a view model that another
		// constructor takes is registered.
		services.AddTransient<EditingFilesViewModel>();
		#endregion
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Adds command line arguments for Debug mode.
	/// </summary>
	private static string[] AddDebugCommandLineArgs(string[] args)
	{
		if (AppInfo.IsDebug)
		{
			return
			[
				.. args,
				CommandLineArguments.ConsoleArg,
				CommandLineArguments.DebugArg
			];
		}

		return args;
	}

	/// <summary>
	/// Applies the UI culture taken from the application settings.
	/// A failure leaves the culture of the operating system in place.
	/// </summary>
	private static void ApplyUiCulture(IServiceProvider provider)
	{
		try
		{
			provider
				.GetRequiredService<IUiCultureService>()
				.Apply(provider
					.GetRequiredService<IAppSettingsStore>()
					.Settings
					.Language);
		}
		catch (Exception ex)
		{
			Trace.WriteLine(ex.ToStringDemystified());
		}
	}

	/// <summary>
	/// Returns the path of the database file and creates its directory.
	/// </summary>
	private static string GetDatabaseFilePath(IServiceProvider provider)
	{
		string directoryPath = provider
			.GetRequiredService<IAppEnvironment>()
			.DatabaseDirectoryPath;

		provider
			.GetRequiredService<IFileSystem>()
			.Directory
			.CreateDirectory(directoryPath);

		return Path.Combine(
			directoryPath,
			AppInfo.AppName + KnownFileExtensions.Sqlite);
	}

	/// <summary>
	/// Writes the critical error in a file and opens it.
	/// </summary>
	private static void ReportCriticalError(Exception ex)
	{
		Debug.Fail(ex.Message);

		string filePath = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
			$"{AppInfo.AppName}_Critical_Errors{KnownFileExtensions.Txt}");

		File.AppendAllText(
			filePath,
			$"[{TimeProvider.System.GetLocalNow().DateTime}] {ex.Message} → {SerilogExtensions.GetSourceInfo()}" + Environment.NewLine);

		Process.Start(new ProcessStartInfo
		{
			FileName = filePath,
			UseShellExecute = true
		});
	}

	/// <summary>
	/// Configures the application services and applies the UI culture.
	/// </summary>
	/// <remarks>
	/// Runs before the XAML tree is loaded, because application-level styles and themes resolve
	/// localized strings at parse time. Nothing resolved here may depend on <see cref="ILogger" />
	/// or on the visual tree: neither exists yet. Skipped without a desktop lifetime, which is the
	/// case for headless tests and for the XAML previewer.
	/// </remarks>
	private void Bootstrap()
	{
		if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
		{
			return;
		}

		ServiceProvider serviceProvider;

		try
		{
			serviceProvider = ConfigureServices(AddDebugCommandLineArgs(desktop
				.Args
				.AsNotNull()));
		}
		catch (Exception ex)
		{
			ReportCriticalError(ex);

			return;
		}

		// The uptime counts from here.
		_ = serviceProvider.GetRequiredService<IAppUptime>();

		Services = serviceProvider;

		ApplyUiCulture(serviceProvider);
	}

	/// <summary>
	/// Configures <see cref="Logger" />.
	/// </summary>
	private Logger ConfigureLogger(IServiceProvider provider)
	{
		ICommandLineOptions options = provider.GetRequiredService<ICommandLineOptions>();

		LoggerConfiguration configuration = new LoggerConfiguration()
			.Enrich.WithExceptionDetails()
			.Enrich.WithDemystifiedStackTraces()
			.MinimumLevel.Is(options.MinimumLogEventLevel)
			.WriteTo.Async(configure =>
			{
				string path = Path.Combine(
					provider.GetRequiredService<IAppEnvironment>().AppDataDirectoryPath,
					"Logs",
					KnownFileExtensions.Txt);

				configure.FileEx(
					path: path,
					periodFormat: "dd.MM.yyyy",
					restrictedToMinimumLevel: options.MinimumLogEventLevel,
					outputTemplate: $"[{{Timestamp:{LogDefaults.TimestampFormat}}}] [{{Level:u3}}] {{Message:lj}}{{NewLine}}{{Exception}}",
					formatProvider: CultureInfo.InvariantCulture,
					rollingInterval: RollingInterval.Day,
					retainedFileCountLimit: 10,
					encoding: TextDefaults.Encoding,
					preserveLogFileName: false,
					rollOnEachProcessRun: false);
			});

		if (options.ShowConsole)
		{
			LogCallbackSink sink = new()
			{
				LogCallback = provider
					.GetRequiredService<IConsoleLog>()
					.Write
			};

			configuration
				.WriteTo
				.Async(config => config.Sink(sink));
		}

		return configuration.CreateLogger();
	}

	/// <summary>
	/// Configures application services.
	/// </summary>
	private ServiceProvider ConfigureServices(string[] args)
	{
		ServiceCollection services = [];

		RegisterServices(services, args);

		return services.BuildServiceProvider();
	}
	#endregion
}
