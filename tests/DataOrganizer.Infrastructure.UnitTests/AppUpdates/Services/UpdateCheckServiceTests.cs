using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.AppUpdates.Dto;
using DataOrganizer.Infrastructure.AppUpdates.Services;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.UnitTests.AppUpdates.TestHelpers.Fakes;
using DataOrganizer.Infrastructure.UnitTests.Settings.TestHelpers.Factories;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.UnitTests.AppUpdates.Services;

/// <summary>
/// Tests of <see cref="UpdateCheckService" /> type.
/// </summary>
[TestFixture]
internal sealed class UpdateCheckServiceTests
{
	#region Methods
	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: carries the version and release URL when an update is available.
	/// </summary>
	[Test]
	public async Task CheckAsync_Carries_Version_And_Url_When_Update_Available()
	{
		// Arrange
		const string url = "https://github.com/alexeyfala/DataOrganizer/releases/tag/v0.2.0";

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = "v0.2.0",
					Url = url
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.Be(new UpdateAvailable
			{
				LatestVersion = "0.2.0",
				ReleaseUrl = url
			});
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: records the offered version so it is not offered again.
	/// </summary>
	[Test]
	public async Task CheckAsync_Records_Notified_Version_When_Update_Available()
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = "v0.2.0",
					Url = "https://example.test/release"
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(settings);

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		await sut.CheckAsync();

		// Assert
		settings.LastNotifiedVersion
			.Should()
			.Be("0.2.0");
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: records the timestamp after a completed request.
	/// </summary>
	[Test]
	public async Task CheckAsync_Records_Timestamp_On_Completed_Request()
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings();

		FakeTimeProvider time = new();

		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(HttpStatusCode.OK, "[]");

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(settings);

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();

		settings.LastUpdateCheckAt
			.Should()
			.Be(time.GetUtcNow());

		settingsStore
			.Received(1)
			.Save();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: reports an update only when the released version is newer.
	/// </summary>
	[TestCase("0.1.0", "v0.2.0", true)]
	[TestCase("0.1.0", "0.2.0", true)]
	[TestCase("0.1.0", "v1.0.0", true)]
	[TestCase("0.1.0", "v0.2.0-beta", true)]
	[TestCase("0.1.0", "v0.1.0", false)]
	[TestCase("0.1.0", "v0.0.9", false)]
	[TestCase("0.1.0", "+99.0", false)]
	[TestCase("", "v0.2.0", false)]
	public async Task CheckAsync_Reports_Update_Only_When_Remote_Is_Newer(
		string currentVersion,
		string tag,
		bool expectedUpdate)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = tag,
					Url = "https://example.test/release"
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			versionProvider
				.CurrentVersion
				.Returns(currentVersion);

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		(result is UpdateAvailable)
			.Should()
			.Be(expectedUpdate);
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: offers a version newer than the one already offered.
	/// </summary>
	[Test]
	public async Task CheckAsync_Reports_Update_When_Newer_Than_Notified()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = "v0.3.0",
					Url = "https://example.test/release"
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings(lastNotifiedVersion: "0.2.0"));

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateAvailable>()
			.Which
			.LatestVersion
			.Should()
			.Be("0.3.0");
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: reports no update on an unsuccessful HTTP status.
	/// </summary>
	[Test]
	public async Task CheckAsync_Returns_None_On_Http_Error()
	{
		// Arrange
		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(HttpStatusCode.InternalServerError);

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();

		settingsStore
			.DidNotReceive()
			.Save();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: reports no update on a malformed response body.
	/// </summary>
	[Test]
	public async Task CheckAsync_Returns_None_On_Malformed_Json()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(HttpStatusCode.OK, "{ not json");

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: reports no update and leaves the timestamp untouched on a transport error
	/// or a timeout of the request.
	/// </summary>
	[Test]
	[TestCaseSource(nameof(TransportFailures))]
	public async Task CheckAsync_Returns_None_On_Transport_Error(Exception failure)
	{
		// Arrange
		AppSettings settings = SettingsFactory.CreateSettings();

		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = new(_ => throw failure);

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(settings);

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();

		settings.LastUpdateCheckAt
			.Should()
			.BeNull();

		settingsStore
			.DidNotReceive()
			.Save();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: reports no update when the running version cannot be parsed.
	/// </summary>
	[Test]
	public async Task CheckAsync_Returns_None_When_Current_Version_Unparseable()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = "v0.2.0",
					Url = "https://example.test/release"
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			versionProvider
				.CurrentVersion
				.Returns("unknown");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: performs the check once the throttle window has elapsed.
	/// </summary>
	[Test]
	public async Task CheckAsync_Runs_After_Throttle_Window_Elapsed()
	{
		// Arrange
		IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = "v0.2.0",
					Url = "https://example.test/release"
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings(lastUpdateCheckAt: time.GetUtcNow() - TimeSpan.FromDays(2.0)));

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateAvailable>();

		factory
			.Received(1)
			.CreateClient(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: skips the draft release and uses the newest published one.
	/// </summary>
	[Test]
	public async Task CheckAsync_Skips_Draft_Releases()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(
					new()
					{
						Draft = true,
						Tag = "v0.3.0",
						Url = "https://example.test/draft"
					},
					new()
					{
						Draft = false,
						Tag = "v0.2.0",
						Url = "https://example.test/published"
					}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateAvailable>()
			.Which
			.LatestVersion
			.Should()
			.Be("0.2.0");
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: does nothing in a Debug build.
	/// </summary>
	[Test]
	public async Task CheckAsync_Skips_In_Debug_Build()
	{
		// Arrange
		IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IBuildInfo buildInfo = Substitute.For<IBuildInfo>();

			buildInfo
				.IsDebug
				.Returns(true);

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(buildInfo);

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();

		factory
			.DidNotReceive()
			.CreateClient(Arg.Any<string>());

		settingsStore
			.DidNotReceive()
			.Save();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: skips the pre-release and uses the newest full release.
	/// </summary>
	[Test]
	public async Task CheckAsync_Skips_Pre_Releases()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(
					new()
					{
						Draft = false,
						Prerelease = true,
						Tag = "v0.3.0",
						Url = "https://example.test/prerelease"
					},
					new()
					{
						Draft = false,
						Tag = "v0.2.0",
						Url = "https://example.test/release"
					}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateAvailable>()
			.Which
			.LatestVersion
			.Should()
			.Be("0.2.0");
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: does not offer a version that was already offered.
	/// </summary>
	[Test]
	public async Task CheckAsync_Skips_Version_Already_Notified()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

			StubHttpMessageHandler handler = StubHttpMessageHandler.FromStatusCode(
				HttpStatusCode.OK,
				Releases(new Release
				{
					Draft = false,
					Tag = "v0.2.0",
					Url = "https://example.test/release"
				}));

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			IAppVersionProvider versionProvider = Substitute.For<IAppVersionProvider>();

			factory
				.CreateClient(Arg.Any<string>())
				.Returns(_ => new HttpClient(handler));

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings(lastNotifiedVersion: "0.2.0"));

			versionProvider
				.CurrentVersion
				.Returns("0.1.0");

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance(versionProvider);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: does nothing when the opt-out is set.
	/// </summary>
	[Test]
	public async Task CheckAsync_Skips_When_Opted_Out()
	{
		// Arrange
		IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

		IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings(checkForUpdates: false));

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();

		factory
			.DidNotReceive()
			.CreateClient(Arg.Any<string>());

		settingsStore
			.DidNotReceive()
			.Save();
	}

	/// <summary>
	/// <see cref="UpdateCheckService.CheckAsync" />: does nothing when the last check is within the throttle window.
	/// </summary>
	[Test]
	public async Task CheckAsync_Skips_Within_Throttle_Window()
	{
		// Arrange
		IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new();

			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings(lastUpdateCheckAt: time.GetUtcNow() - TimeSpan.FromHours(1.0)));

			builder.RegisterInstance(factory);

			builder.RegisterInstance(settingsStore);

			builder.RegisterInstance<TimeProvider>(time);
		});

		UpdateCheckService sut = mock.Create<UpdateCheckService>();

		// Act
		UpdateCheckResult result = await sut.CheckAsync();

		// Assert
		result
			.Should()
			.BeOfType<UpdateNotAvailable>();

		factory
			.DidNotReceive()
			.CreateClient(Arg.Any<string>());
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Serializes a GitHub releases array from the given releases.
	/// </summary>
	private static string Releases(params Release[] releases)
	{
		string items = string.Join(
			",",
			releases.Select(static x =>
				$$"""{"tag_name":"{{x.Tag}}","html_url":"{{x.Url}}","draft":{{(x.Draft ? "true" : "false")}},"prerelease":{{(x.Prerelease ? "true" : "false")}}}"""));

		return $"[{items}]";
	}

	/// <summary>
	/// Failures a request to GitHub can end with: a transport error and a timeout.
	/// </summary>
	private static Exception[] TransportFailures() =>
	[
		new HttpRequestException("boom"),
		new TaskCanceledException("timeout")
	];
	#endregion

	#region Nested Types
	/// <summary>
	/// A release the stub of GitHub returns.
	/// </summary>
	private sealed record Release
	{
		#region Properties
		/// <summary>
		/// Whether the release is a draft.
		/// </summary>
		public required bool Draft { get; init; }

		/// <summary>
		/// Whether the release is a pre-release; a full release when not set.
		/// </summary>
		public bool Prerelease { get; init; }

		/// <summary>
		/// Tag of the release, such as <c>v0.2.0</c>.
		/// </summary>
		public required string Tag { get; init; }

		/// <summary>
		/// Address of the page of the release.
		/// </summary>
		public required string Url { get; init; }
		#endregion
	}
	#endregion
}
