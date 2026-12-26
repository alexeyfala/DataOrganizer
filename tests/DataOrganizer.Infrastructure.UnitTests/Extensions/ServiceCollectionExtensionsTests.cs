using AwesomeAssertions;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.AppUpdates.Services;
using DataOrganizer.Infrastructure.Extensions;
using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Services;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Common;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace DataOrganizer.Infrastructure.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="ServiceCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class ServiceCollectionExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddInfrastructureServices" />: files and folders are shown the way of the
	/// operating system the application runs on.
	/// </summary>
	[Test]
	public void AddInfrastructureServices_Picks_The_Explorer_Manager_Of_The_Operating_System()
	{
		// Arrange
		Type expected = OperatingSystem.IsWindows()
			? typeof(WindowsExplorerManager)
			: OperatingSystem.IsLinux() ? typeof(LinuxExplorerManager) : typeof(MacOSExplorerManager);

		ServiceCollection services = [];

		// Act
		services.AddInfrastructureServices([]);

		// Assert
		services
			.Should()
			.ContainSingle(x => x.ServiceType == typeof(IExplorerManager))
			.Which
			.ImplementationType
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddInfrastructureServices" />: the client of the GitHub releases names the
	/// app and pins the format of the answers of GitHub.
	/// </summary>
	[Test]
	public void AddInfrastructureServices_Sets_The_Headers_GitHub_Asks_For()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddInfrastructureServices([]);

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		using HttpClient client = provider
			.GetRequiredService<IHttpClientFactory>()
			.CreateClient(UpdateCheckService.HttpClientName);

		// Assert
		HttpRequestHeaders headers = client.DefaultRequestHeaders;

		headers.UserAgent.ToString()
			.Should()
			.Be($"{AppInfo.AppName}/{AppInfo.AppVersion}");

		headers.Accept.ToString()
			.Should()
			.Be("application/vnd.github+json");

		headers.GetValues("X-GitHub-Api-Version")
			.Should()
			.Equal("2022-11-28");
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddInfrastructureServices" />: the settings view, the dialog and the editor
	/// share one settings session, so the edits the view makes are the ones the editor saves.
	/// </summary>
	[Test]
	public void AddInfrastructureServices_Shares_One_Settings_Session()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddInfrastructureServices([]);

		// The session is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IAppSettingsWriter>());

		services.AddSingleton(Substitute.For<IAppThemeService>());

		services.AddSingleton(Substitute.For<ISettingsApplier>());

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<ISettingsCloseGuard>(),
			provider.GetRequiredService<ISettingsCommit>(),
			provider.GetRequiredService<ISettingsDraft>(),
			provider.GetRequiredService<ISettingsDraft>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}

	/// <summary>
	/// <see cref="ServiceCollectionExtensions.AddInfrastructureServices" />: the settings are one object for the whole
	/// application, so the changes the settings session writes are the ones every reader gets.
	/// </summary>
	[Test]
	public void AddInfrastructureServices_Shares_One_Settings_Store()
	{
		// Arrange
		ServiceCollection services = [];

		services.AddInfrastructureServices([]);

		// The store is built with doubles of its dependencies, so nothing else of the container is built.
		services.AddSingleton(Substitute.For<IAppEnvironment>());

		services.AddSingleton(Substitute.For<IJsonFileStore>());

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		object[] roles =
		[
			provider.GetRequiredService<IAppSettingsStore>(),
			provider.GetRequiredService<IAppSettingsWriter>(),
			provider.GetRequiredService<IAppSettingsStore>()
		];

		// Assert
		roles
			.Should()
			.AllSatisfy(x => x.Should().BeSameAs(roles[0]));
	}
	#endregion
}
