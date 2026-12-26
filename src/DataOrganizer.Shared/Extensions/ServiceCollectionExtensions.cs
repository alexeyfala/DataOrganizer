using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.Threading.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics.CodeAnalysis;

namespace DataOrganizer.Shared.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers <typeparamref name="TImplementation" /> as a singleton
	/// <typeparamref name="TService" /> and a <see cref="Lazy{T}" /> wrapper around it.
	/// </summary>
	public static IServiceCollection AddLazySingleton<TService, TImplementation>(this IServiceCollection target)
		where TService : class
		where TImplementation : class, TService
	{
		target.AddSingleton<TService, TImplementation>();

		return AddLazySingleton<TService>(target);
	}

	/// <summary>
	/// Registers the services of the <c>DataOrganizer.Shared</c> project.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Only registrations, which the tests of the application check")]
	public static IServiceCollection AddSharedServices(this IServiceCollection services)
	{
		services.AddTransient<IAppProcess, AppProcess>();
		services.AddTransient<IAtomicFileWriter, AtomicFileWriter>();
		services.AddTransient<IFileEraser, FileEraser>();
		services.AddTransient<IJsonSerializer, SystemTextJsonSerializer>();
		services.AddTransient<IPlatform, Platform>();
		services.AddTransient<IProcessFinder, ProcessManager>();
		services.AddTransient<IProcessLauncher, ProcessManager>();
		services.AddTransient<IProcessRunner, ProcessManager>();
		services.AddTransient<IUiTimer, UiTimer>();

		return services;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Registers a singleton <see cref="Lazy{T}" /> wrapper over an already registered
	/// <typeparamref name="TService" />.
	/// </summary>
	private static IServiceCollection AddLazySingleton<TService>(IServiceCollection target) where TService : class
	{
		return target.AddSingleton(x => new Lazy<TService>(x.GetRequiredService<TService>));
	}
	#endregion
}
