namespace DataOrganizer.Infrastructure.AppInstance.Interfaces;

/// <summary>
/// Ends the process of the application.
/// </summary>
public interface IProcessTerminator
{
	#region Methods
	/// <summary>
	/// Ends the process with exit code 0.
	/// </summary>
	void Terminate();
	#endregion
}
