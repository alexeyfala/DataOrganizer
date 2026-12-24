using DataOrganizer.Hierarchy.MultipleSelection.Interfaces;
using DataOrganizer.Hierarchy.MultipleSelection.Services;
using DataOrganizer.Hierarchy.Services;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Hierarchy.Storage.Services;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using Mapster;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics;

namespace DataOrganizer.Hierarchy.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers the services of the <c>DataOrganizer.Hierarchy</c> project.
	/// </summary>
	public static IServiceCollection AddHierarchyServices(this IServiceCollection services)
	{
		services.AddTransient<ICheckMarks, CheckMarks>();
		services.AddTransient<IEntityLoader, EntityLoader>();
		services.AddTransient<IEntityPropertyWriter, EntityPropertyWriter>();
		services.AddTransient<IHierarchyEditor, HierarchyEditor>();

		services.AddMapster();

		services.AddSingleton(CreateMapperConfig());

		return services;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the mapping rules that every <see cref="MapsterMapper.IMapper" /> of the application uses.
	/// </summary>
	private static TypeAdapterConfig CreateMapperConfig()
	{
		TypeAdapterConfig config = new();

		config.Apply(new EntityMappingRegister());

		// Stryker disable once all : names a wrong mapping rule to the developer, in the Debug build only
		if (AppInfo.IsDebug)
		{
			try
			{
				config.Compile();
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToStringDemystified());

				// A break under a test runner would stop a batch debug run.
				if (!AppDomain
					.CurrentDomain
					.IsRunningFromNUnit())
				{
					Debugger.Break();
				}

				// Temporarily add .IgnoreNonMapped(true) to the problematic mapping,
				// then remove one property at a time using .Map(dest => dest.PropertyName, src => src.PropertyName)
				// until you find the one that breaks the compilation.
			}
		}

		return config;
	}
	#endregion
}
