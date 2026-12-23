using DataOrganizer.SystemIntegration.FileExecution.Dto;

namespace DataOrganizer.SystemIntegration.FileExecution.Interfaces;

/// <summary>
/// Describes a program the user chose by its file for the list of programs that can open a file.
/// </summary>
public interface IAppInfoFactory
{
	#region Methods
	/// <summary>
	/// Builds an <see cref="AssociatedAppInfo" /> from a user-chosen executable path; <c>null</c> when
	/// <paramref name="appPath" /> is empty or the operating system has no picker of programs.
	/// </summary>
	AssociatedAppInfo? CreateFromPath(string appPath);
	#endregion
}
