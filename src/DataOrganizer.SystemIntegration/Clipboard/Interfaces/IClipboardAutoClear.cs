namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Schedules an automatic clear of the system clipboard shortly after this application places
/// sensitive content there, provided the content is still present when the timeout elapses.
/// </summary>
internal interface IClipboardAutoClear
{
	#region Methods
	/// <summary>
	/// Starts (or restarts) the auto-clear countdown.
	/// </summary>
	void Arm();
	#endregion
}
