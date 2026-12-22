namespace DataOrganizer.Security.Interfaces;

/// <summary>
/// Session key store whose keys can be dropped all at once.
/// </summary>
internal interface IKeeperKeyStore : ISessionKeyStore
{
	#region Methods
	/// <summary>
	/// Drops the keys of every keeper together with the session secret.
	/// </summary>
	void LockAll();
	#endregion
}
