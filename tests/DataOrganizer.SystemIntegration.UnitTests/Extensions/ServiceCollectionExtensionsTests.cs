using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Extensions;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Serilog;
using SharpHook;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: a program the user chose by its file is
	/// described the way of the operating system the application runs on.
	/// </summary>
	[Test]
	public void AddSystemIntegrationServices_Picks_The_App_Info_Factory_Of_The_Operating_System()
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		services.AddSystemIntegrationServices();

		// Assert
		services
			.Should()
			.ContainSingle(x => x.ServiceType == typeof(IAppInfoFactory))
			.Which
			.ImplementationType
			.Should()
			.Be(OperatingSystem.IsWindows() ? typeof(WindowsAppInfoFactory) : typeof(UnsupportedAppInfoFactory));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the program that opens a file is chosen
	/// the way of the operating system the application runs on.
	/// </summary>
	[Test]
	public void AddSystemIntegrationServices_Picks_The_App_Resolver_Of_The_Operating_System()
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		services.AddSystemIntegrationServices();

		// Assert
		services
			.Should()
			.ContainSingle(x => x.ServiceType == typeof(IAppResolver))
			.Which
			.ImplementationType
			.Should()
			.Be(OperatingSystem.IsWindows() ? typeof(WindowsAppResolver) : typeof(SystemAppResolver));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the programs that hold a file opened in
	/// the operating system are looked for only where the operating system can tell them.
	/// </summary>
	[Test]
	public void AddSystemIntegrationServices_Picks_The_File_Holder_Finder_Of_The_Operating_System()
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		services.AddSystemIntegrationServices();

		// Assert
		services
			.Should()
			.ContainSingle(x => x.ServiceType == typeof(IExecutingFileHolderFinder))
			.Which
			.ImplementationType
			.Should()
			.Be(OperatingSystem.IsWindows()
				? typeof(WindowsExecutingFileHolderFinder)
				: typeof(UnsupportedExecutingFileHolderFinder));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the clipboard log is one for the whole
	/// application, so the entries the user works with are the ones the background tracking captures and the stored
	/// log merges into.
	/// </summary>
	[Test]
	public async Task AddSystemIntegrationServices_Shares_One_Clipboard_Log()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddSystemIntegrationServices();

		// The log is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IClipboardAccessor>());

		services.AddSingleton(Substitute.For<IClipboardAutoClear>());

		services.AddSingleton(Substitute.For<IClipboardClearRetry>());

		services.AddSingleton(Substitute.For<IClipboardGate>());

		services.AddSingleton(Substitute.For<IClipboardHistory>());

		services.AddSingleton(Substitute.For<IDispatcherAccessor>());

		services.AddSingleton(Substitute.For<ILogger>());

		services.AddSingleton(Substitute.For<IMessenger>());

		services.AddSingleton(Substitute.For<ITaskExceptionHandler>());

		services.AddSingleton(Substitute.For<IToastNotifier>());

		services.AddSingleton<TimeProvider>(new FakeTimeProvider());

		await using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<IClipboardLogMerger>(),
			provider.GetRequiredService<IClipboardLogRunner>(),
			provider.GetRequiredService<IClipboardLogService>(),
			provider.GetRequiredService<IClipboardLogMerger>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the clipboard log has one owner of its file
	/// for the whole application, so the history the password unlocks is the one saved as the log changes.
	/// </summary>
	[Test]
	public async Task AddSystemIntegrationServices_Shares_One_Clipboard_Log_Persistence()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddSystemIntegrationServices();

		// The owner is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IAppSettingsStore>());

		services.AddSingleton(Substitute.For<IClipboardLogMerger>());

		services.AddSingleton(Substitute.For<IClipboardLogStore>());

		services.AddSingleton(Substitute.For<IDispatcherAccessor>());

		services.AddSingleton(Substitute.For<ILogger>());

		services.AddSingleton(Substitute.For<IMessenger>());

		services.AddSingleton(Substitute.For<ITaskExceptionHandler>());

		services.AddSingleton<TimeProvider>(new FakeTimeProvider());

		await using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<IClipboardLogPersistenceCoordinator>(),
			provider.GetRequiredService<IClipboardLogUnlock>(),
			provider.GetRequiredService<IClipboardLogPersistenceCoordinator>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the copy history is one for the whole
	/// application, so every window and the hotkeys add to the same list, and the list read and stored is that one.
	/// </summary>
	[Test]
	public void AddSystemIntegrationServices_Shares_One_Copy_History()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddSystemIntegrationServices();

		// The history is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IMessenger>());

		services.AddSingleton(Substitute.For<IWindowSettingsStore>());

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<ICopyHistory>(),
			provider.GetRequiredService<ICopyHistoryCleaner>(),
			provider.GetRequiredService<ICopyHistoryRecorder>(),
			provider.GetRequiredService<ICopyHistoryStore>(),
			provider.GetRequiredService<ICopyHistory>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the executing files have one owner for
	/// the whole application, so every main window lists the files that the scenario runs.
	/// </summary>
	[Test]
	public void AddSystemIntegrationServices_Shares_One_Owner_Of_The_Executing_Files()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddSystemIntegrationServices();

		// The owner is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IDispatcherAccessor>());

		services.AddSingleton(Substitute.For<IExecutionEngine>());

		services.AddSingleton(Substitute.For<ILogger>());

		services.AddSingleton(Substitute.For<IMessenger>());

		services.AddSingleton(Substitute.For<ITaskExceptionHandler>());

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<IExecutingFiles>(),
			provider.GetRequiredService<IFileExecutor>(),
			provider.GetRequiredService<IExecutingFiles>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddSystemIntegrationServices" />: the global hook has one owner for the whole
	/// application, so the hotkey editor stops the hook that the tracking of the hotkeys started.
	/// </summary>
	[Test]
	public void AddSystemIntegrationServices_Shares_One_Owner_Of_The_Global_Hook()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddSystemIntegrationServices();

		// The owner is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IGlobalHook>());

		services.AddSingleton(Substitute.For<ILogger>());

		services.AddSingleton(Substitute.For<IMessenger>());

		services.AddSingleton(Substitute.For<ITaskExceptionHandler>());

		services.AddSingleton<TimeProvider>(new FakeTimeProvider());

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<IGlobalHookControl>(),
			provider.GetRequiredService<IGlobalHookRunner>(),
			provider.GetRequiredService<IGlobalHookControl>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}
	#endregion
}
