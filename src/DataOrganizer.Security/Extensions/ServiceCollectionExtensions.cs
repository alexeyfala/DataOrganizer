using DataOrganizer.Security.Interfaces;
using DataOrganizer.Security.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DataOrganizer.Security.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers a session key store of its own, a singleton taken under <paramref name="key" />.
	/// </summary>
	public static IServiceCollection AddKeyedSessionKeyStore(this IServiceCollection target, string key)
	{
		return target.AddKeyedSingleton<ISessionKeyStore, SessionKeyStore>(key);
	}
	#endregion
}
