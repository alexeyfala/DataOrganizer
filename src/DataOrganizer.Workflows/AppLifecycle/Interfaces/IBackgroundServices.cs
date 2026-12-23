using System.Threading.Tasks;

namespace DataOrganizer.Workflows.AppLifecycle.Interfaces;

/// <summary>
/// Starts and stops the services that run in the background for the whole application: the hotkey tracking, the
/// clipboard history with its saving and the auto-lock countdown.
/// </summary>
internal interface IBackgroundServices
{
	#region Methods
	/// <summary>
	/// Starts the saving of the clipboard history and the services the settings turn on.
	/// </summary>
	void Start();

	/// <summary>
	/// Stops the services.
	/// </summary>
	Task StopAsync();
	#endregion
}
