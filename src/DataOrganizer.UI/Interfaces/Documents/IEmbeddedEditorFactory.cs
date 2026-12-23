using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.UI.ViewModels;

namespace DataOrganizer.UI.Interfaces.Documents;

/// <summary>
/// Creates the view models of the editors of files opened in the built-in editor.
/// </summary>
internal interface IEmbeddedEditorFactory
{
	#region Methods
	/// <summary>
	/// Creates the editor of a file by its kind, ready to load it; <c>null</c> for a kind that has no editor.
	/// </summary>
	EmbeddedEditorViewModelBase? Create(FileDto file);
	#endregion
}
