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

	/// <summary>
	/// Registers the services of the <c>DataOrganizer.Security</c> project.
	/// </summary>
	public static IServiceCollection AddSecurityServices(this IServiceCollection services)
	{
		services.AddTransient<IContentCipher, ContentCipher>();
		services.AddTransient<IContentKeys, ContentVisibility>();
		services.AddTransient<IContentVisibility, ContentVisibility>();
		services.AddTransient<IDekCipher, EncryptionService>();
		services.AddTransient<IDekDecryptor, EncryptionService>();
		services.AddTransient<IDekRewrapper, DekRewrapper>();
		services.AddTransient<IDekWrapperUpdater, EncryptionService>();
		services.AddTransient<IEncryptedContentWriter, EncryptedContentWriter>();
		services.AddTransient<IEncryptionFailureReporter, EncryptionFailureReporter>();
		services.AddTransient<IFolderCipher, FolderCipher>();
		services.AddTransient<IFolderContentsConverter, FolderContentsConverter>();
		services.AddTransient<IFolderProtection, FolderProtection>();
		services.AddTransient<IKeeperDekWriter, KeeperDekWriter>();
		services.AddTransient<IKeeperUnlocker, KeeperUnlocker>();
		services.AddTransient<IPasswordDekWrapper, EncryptionService>();
		services.AddTransient<ISessionDekWrapper, EncryptionService>();

		services.AddSingleton<IAutoLockService, AutoLockService>();
		services.AddSingleton<IKeeperKeyStore>(static x => x.GetRequiredService<SessionKeyStore>());
		services.AddSingleton<ISessionKeyStore>(static x => x.GetRequiredService<SessionKeyStore>());
		services.AddSingleton<SessionKeyStore>();

		return services;
	}
	#endregion
}
