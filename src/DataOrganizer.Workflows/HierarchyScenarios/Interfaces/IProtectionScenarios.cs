using DataOrganizer.Hierarchy.Dto;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.HierarchyScenarios.Interfaces;

/// <summary>
/// Runs the protection commands of the tree whole: saves the open editors, closes the open files, protects or shows or
/// hides the contents and tells the auto-lock.
/// </summary>
public interface IProtectionScenarios
{
	#region Methods
	/// <summary>
	/// Changes the password of a password keeper once its open files are closed.
	/// </summary>
	Task ChangePasswordAsync(FolderDto folder);

	/// <summary>
	/// Decrypts the files of a password keeper once its open files are closed.
	/// </summary>
	Task DecryptFolderAsync(FolderDto folder);

	/// <summary>
	/// Encrypts the files of a folder once its open files are closed.
	/// </summary>
	Task EncryptFolderAsync(FolderDto folder);

	/// <summary>
	/// Hides every decrypted contents of the tree; <c>true</c> when they are hidden.
	/// </summary>
	Task<bool> HideAllContentsAsync();

	/// <summary>
	/// Hides the contents of a file; <c>true</c> when they are hidden.
	/// </summary>
	Task<bool> HideFileContentsAsync(FileDto file);

	/// <summary>
	/// Hides the contents of the files of a folder; <c>true</c> when they are hidden.
	/// </summary>
	Task<bool> HideFolderContentsAsync(FolderDto folder);

	/// <summary>
	/// Hides every decrypted contents once the auto-lock expires: the open files close without a question and the editor
	/// tabs of the work session are dropped with the marks of their files.
	/// </summary>
	Task LockAsync();

	/// <summary>
	/// Decrypts the contents of a file for the session; <c>true</c> when they are shown.
	/// </summary>
	Task<bool> ShowFileContentsAsync(FileDto file);

	/// <summary>
	/// Decrypts the contents of the files of a folder for the session; <c>true</c> when they are shown.
	/// </summary>
	Task<bool> ShowFolderContentsAsync(FolderDto folder);
	#endregion
}
