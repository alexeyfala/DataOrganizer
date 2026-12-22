using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// Puts copied files into the copy history.
/// </summary>
internal interface ICopyHistoryRecorder
{
	#region Methods
	/// <summary>
	/// Puts a copied file at the top; a shown list moves it there at once only when <paramref name="showAtOnce" />.
	/// </summary>
	void Add(FileDto file, bool showAtOnce);
	#endregion
}
