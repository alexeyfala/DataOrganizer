using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Takes copied files out of the copy history.
/// </summary>
public interface ICopyHistoryCleaner
{
	#region Methods
	/// <summary>
	/// Forgets every copied file and the chosen one.
	/// </summary>
	void Clear();

	/// <summary>
	/// Forgets a copied file.
	/// </summary>
	void Remove(FileDto file);
	#endregion
}
