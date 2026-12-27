using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Constants;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Constants;
using DataOrganizer.Infrastructure.Notifications.Dto;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.UI.Interfaces;
using DataOrganizer.UI.Services;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.Templates;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.Workflows.AppLifecycle.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests;

/// <summary>
/// Tests of <see cref="App" /> type.
/// </summary>
[TestFixture]
internal sealed partial class AppTests
{
	#region Data
	/// <summary>
	/// Company that every assembly of the solution carries.
	/// </summary>
	private static readonly string? OwnCompany = GetCompany(typeof(App).Assembly);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="App.Initialize" />: the application has a menu of its own with no items, so the application menu of
	/// macOS gets no "About Avalonia".
	/// </summary>
	[AvaloniaTest]
	public void Initialize_Leaves_The_Application_Menu_Empty()
	{
		// Act
		NativeMenu? menu = NativeMenu.GetMenu(Application.Current!);

		// Assert
		menu
			.Should()
			.NotBeNull();

		menu!.Items
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: a class registered as a singleton under its own type is handed out under other
	/// types only through factories, so the container builds it once and its state stays shared; a keyed service is an object
	/// of its own.
	/// </summary>
	[AvaloniaTest]
	public void RegisterServices_Builds_Each_Shared_Singleton_Once()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		HashSet<Type> shared =
		[
			.. services
				.Where(static x => x is { IsKeyedService: false, Lifetime: ServiceLifetime.Singleton }
					&& x.ImplementationType == x.ServiceType)
				.Select(static x => x.ServiceType)
		];

		// Act
		string[] duplicated =
		[
			.. services
				.Where(static x => !x.IsKeyedService)
				.Select(static x => new { x.ServiceType, Implementation = x.ImplementationType })
				.Where(x => x.Implementation is { } implementation
					&& implementation != x.ServiceType
					&& shared.Contains(implementation))
				.Select(static x => $"{x.ServiceType.Name} -> {x.Implementation!.Name}")
		];

		// Assert
		shared
			.Should()
			.NotBeEmpty();

		duplicated
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the controller that starts and stops the application is built with everything
	/// behind it. A circle of services that runs through a factory shows only here, not in the checks of the container.
	/// </summary>
	[AvaloniaTest]
	public async Task RegisterServices_Builds_The_Application_Controller()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		// The environment of the test keeps the folders of the application untouched.
		services.AddSingleton(Substitute.For<IAppEnvironment>());

		// The messages of other tests do not reach the controller.
		services.AddSingleton<IMessenger>(new StrongReferenceMessenger());

		await using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		Func<IAppController> act = provider.GetRequiredService<IAppController>;

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the view model of the console, which the view factory builds with no
	/// registration of its own, finds every dependency, the text of its log included.
	/// </summary>
	[AvaloniaTest]
	public void RegisterServices_Builds_The_Console_View_Model()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		// The environment of the test keeps the folders of the application untouched.
		services.AddSingleton(Substitute.For<IAppEnvironment>());

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		using ConsoleViewModel result = ActivatorUtilities.CreateInstance<ConsoleViewModel>(provider);

		// Assert
		result.Document
			.Should()
			.BeOfType<AvaloniaLogText>();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the logger that also writes into the console is built, though the console and
	/// the services it uses log through that logger.
	/// </summary>
	[AvaloniaTest]
	public async Task RegisterServices_Builds_The_Logger_That_Writes_Into_The_Console()
	{
		// Arrange
		ServiceCollection services = [];

		string[] args = [CommandLineArguments.ConsoleArg];

		((App)Application.Current!).RegisterServices(services, args);

		// The environment of the test keeps the folders of the application untouched.
		services.AddSingleton(Substitute.For<IAppEnvironment>());

		await using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		Task<ILogger> task = Task.Run(() => provider.GetRequiredService<ILogger>());

		// Assert
		// The limit only guards against a hang of the logger that logs through itself.
		Func<Task> wait = () => task.WithHangLimitAsync();

		await wait
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: every view model the view factory builds, which needs no registration of its
	/// own, finds the dependencies of its constructor, so a missing one is named here instead of when its view opens.
	/// </summary>
	[AvaloniaTest]
	[Guard]
	public void RegisterServices_Gives_Every_View_Model_Of_The_View_Factory_Its_Dependencies()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		Type[] viewModels =
		[
			.. RepositoryFiles
				.EnumerateProjectCode()
				.SelectMany(static x => CreatedViewModelRegex().Matches(x.Text))
				.Select(static x => x.Groups["name"].Value)
				.Distinct(StringComparer.Ordinal)
				.Select(static x => typeof(App).Assembly.GetTypes().Single(type => type.Name == x))
		];

		// Act
		string[] unsatisfied =
		[
			.. viewModels
				.Select(x => DescribeMissingDependencies(services, x))
				.Where(static x => x.Length > 0)
		];

		// Assert
		viewModels
			.Should()
			.NotBeEmpty();

		unsatisfied
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the view models get the registry of grammars the editor controls use, so
	/// the grammars are read once.
	/// </summary>
	[AvaloniaTest]
	public void RegisterServices_Gives_The_Syntax_Registry_Of_The_Editor_Controls()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		ISyntaxRegistry result = provider.GetRequiredService<ISyntaxRegistry>();

		// Assert
		result
			.Should()
			.BeSameAs(SyntaxRegistry.Instance);
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: every singleton of the application registered by its type keeps state of its
	/// own, so a service without state stays a transient.
	/// </summary>
	[AvaloniaTest]
	public void RegisterServices_Keeps_Only_Stateful_Singletons()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		Type[] singletons =
		[
			.. services
				.Where(static x => x.Lifetime == ServiceLifetime.Singleton)
				.Select(GetImplementationType)
				.OfType<Type>()
				.Where(IsOwnType)
				.Distinct()
		];

		// Act
		string[] stateless =
		[
			.. singletons
				.Where(static x => !HasState(x))
				.Select(static x => x.Name)
		];

		// Assert
		singletons
			.Should()
			.NotBeEmpty();

		stateless
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the container accepts the registrations when it checks them on build, so a
	/// missing dependency or a type that depends on itself through constructors is named here, not at startup.
	/// </summary>
	[AvaloniaTest]
	public void RegisterServices_Passes_The_Checks_Of_The_Container()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		ServiceProviderOptions options = new()
		{
			ValidateOnBuild = true,
			ValidateScopes = true
		};

		// Act
		Action act = () => services
			.BuildServiceProvider(options)
			.Dispose();

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: a service of the application is registered once under its key, as the
	/// container hands out only the last of several registrations; one that a constructor takes as a sequence may have
	/// several.
	/// </summary>
	[AvaloniaTest]
	public void RegisterServices_Registers_Each_Service_Once()
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		ServiceDescriptor[] own = [.. services.Where(static x => IsOwnType(x.ServiceType))];

		HashSet<Type> sequences =
		[
			.. own
				.Select(GetImplementationType)
				.OfType<Type>()
				.SelectMany(static x => x.GetConstructors())
				.SelectMany(static x => x.GetParameters())
				.Select(static x => x.ParameterType)
				.Where(static x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEnumerable<>))
				.Select(static x => x.GetGenericArguments()[0])
		];

		// Act
		string[] repeated =
		[
			.. own
				.GroupBy(static x => new { x.ServiceType, x.ServiceKey })
				.Where(x => x.Count() > 1 && !sequences.Contains(x.Key.ServiceType))
				.Select(static x => x.Key.ServiceType.Name)
		];

		// Assert
		own
			.Should()
			.NotBeEmpty();

		repeated
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the services the application itself resolves are registered, though no
	/// constructor names them.
	/// </summary>
	[AvaloniaTest]
	[TestCase(typeof(DocumentTabTemplate))]
	[TestCase(typeof(IAppController))]
	[TestCase(typeof(IUiCultureService))]
	public void RegisterServices_Registers_The_Services_The_Application_Resolves(Type serviceType)
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		((App)Application.Current!).RegisterServices(services, []);

		// Assert
		services
			.Should()
			.Contain(x => x.ServiceType == serviceType);
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the services the markup resolves are registered, though no constructor names
	/// them.
	/// </summary>
	[AvaloniaTest]
	[TestCase(typeof(IClipboardTextWriter))]
	[TestCase(typeof(IFilePreviewReader))]
	[TestCase(typeof(INoteReader))]
	[TestCase(typeof(ISnackbarPresenter))]
	public void RegisterServices_Registers_The_Services_The_Markup_Resolves(Type serviceType)
	{
		// Arrange
		ServiceCollection services = [];

		// Act
		((App)Application.Current!).RegisterServices(services, []);

		// Assert
		services
			.Should()
			.Contain(x => x.ServiceType == serviceType);
	}

	/// <summary>
	/// <see cref="App.RegisterServices" />: the notifications post to the presenter that the snackbar host of the window
	/// is handed to.
	/// </summary>
	[AvaloniaTest]
	[TestCase(SnackbarHostIdentifiers.Main)]
	[TestCase(SnackbarHostIdentifiers.Notepad)]
	public void RegisterServices_Shares_One_Snackbar_Presenter_Per_Host(string hostIdentifier)
	{
		// Arrange
		ServiceCollection services = [];

		((App)Application.Current!).RegisterServices(services, []);

		using ServiceProvider provider = services.BuildServiceProvider();

		// Act
		ISnackbarPresenter attached = provider.GetRequiredKeyedService<ISnackbarPresenter>(hostIdentifier);

		IMessagePresenter<SnackbarContent> posted = provider.GetRequiredKeyedService<IMessagePresenter<SnackbarContent>>(
			hostIdentifier);

		// Assert
		posted
			.Should()
			.BeSameAs(attached);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// <c>True</c> when a parameter can be obtained from the registrations.
	/// </summary>
	private static bool CanResolve(ServiceCollection services, ParameterInfo parameter)
	{
		if (parameter.HasDefaultValue || parameter.ParameterType == typeof(IServiceProvider))
		{
			return true;
		}

		Type type = parameter.ParameterType;

		if (parameter.GetCustomAttribute<FromKeyedServicesAttribute>() is { } keyed)
		{
			return services.Any(x => x.IsKeyedService
				&& x.ServiceType == type
				&& Equals(x.ServiceKey, keyed.Key));
		}

		if (services.Any(x => !x.IsKeyedService && x.ServiceType == type))
		{
			return true;
		}

		if (!type.IsGenericType)
		{
			return false;
		}

		Type definition = type.GetGenericTypeDefinition();

		// A sequence is satisfied by any number of registrations, an open generic by a closed request.
		return definition == typeof(IEnumerable<>)
			|| services.Any(x => !x.IsKeyedService && x.ServiceType == definition);
	}

	/// <summary>
	/// A view model the code asks the view factory for, by the name of its type.
	/// </summary>
	[GeneratedRegex(@"CreateViewModel<(?<name>\w+ViewModel)>")]
	private static partial Regex CreatedViewModelRegex();

	/// <summary>
	/// Names the dependencies no constructor of a type can obtain; empty when the type can be built.
	/// </summary>
	private static string DescribeMissingDependencies(ServiceCollection services, Type implementationType)
	{
		ConstructorInfo[] constructors = implementationType.GetConstructors();

		if (constructors.Length == 0)
		{
			return string.Empty;
		}

		List<string> missingPerConstructor = [];

		foreach (ConstructorInfo constructor in constructors)
		{
			string[] missing =
			[
				.. constructor
					.GetParameters()
					.Where(x => !CanResolve(services, x))
					.Select(x => x.ParameterType.Name)
			];

			if (missing.Length == 0)
			{
				return string.Empty;
			}

			missingPerConstructor.Add(string.Join(", ", missing));
		}

		return $"{implementationType.Name} needs {string.Join(" | ", missingPerConstructor)}";
	}

	/// <summary>
	/// Company named in the attributes of an assembly.
	/// </summary>
	private static string? GetCompany(Assembly assembly)
	{
		return assembly
			.GetCustomAttribute<AssemblyCompanyAttribute>()?
			.Company;
	}

	/// <summary>
	/// Type a registration builds, or <c>null</c> when it hands out an instance or a factory.
	/// </summary>
	private static Type? GetImplementationType(ServiceDescriptor descriptor)
	{
		return descriptor.IsKeyedService
			? descriptor.KeyedImplementationType
			: descriptor.ImplementationType;
	}

	/// <summary>
	/// <c>True</c> when the class or one of its bases keeps a field that can be reassigned or whose type none of its
	/// constructors receives.
	/// </summary>
	private static bool HasState(Type type)
	{
		for (Type? current = type; current is not null && current != typeof(object); current = current.BaseType)
		{
			HashSet<Type> received =
			[
				.. current
					.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
					.SelectMany(static x => x.GetParameters())
					.Select(static x => x.ParameterType)
			];

			FieldInfo[] fields = current.GetFields(BindingFlags.Instance
				| BindingFlags.Public
				| BindingFlags.NonPublic
				| BindingFlags.DeclaredOnly);

			if (fields.Any(x => !x.IsInitOnly || !received.Contains(x.FieldType)))
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// <c>True</c> for a closed type of the application itself.
	/// </summary>
	private static bool IsOwnType(Type? type)
	{
		return type is { ContainsGenericParameters: false } && GetCompany(type.Assembly) == OwnCompany;
	}
	#endregion
}
