namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Coordinates on-disk persistence (encryption + storage) of the clipboard log, saving and erasing it as the log
/// changes.
/// </summary>
public interface IClipboardLogPersistenceCoordinator
{
	#region Methods
	/// <summary>
	/// Disables on-disk persistence: erases the stored journal and key and forgets the
	/// in-session key.
	/// </summary>
	void DisablePersistence();

	/// <summary>
	/// Subscribes to clipboard history change notifications for the application lifetime.
	/// Call once at startup.
	/// </summary>
	void Start();
	#endregion
}
