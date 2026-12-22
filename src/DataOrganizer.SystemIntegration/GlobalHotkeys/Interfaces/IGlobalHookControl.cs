namespace DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;

/// <summary>
/// Owns the process-wide global keyboard hook and tells its state.
/// </summary>
internal interface IGlobalHookControl : IGlobalHookRunner
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the hook is running.
	/// </summary>
	bool IsRunning { get; }
	#endregion
}
