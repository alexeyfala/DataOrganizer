using DataOrganizer.Documents.Editor.Dto;
using System;

namespace DataOrganizer.Documents.Editor.Interfaces;

/// <summary>
/// Places to show in the files of the built-in editor, each kept until the editor of its file takes it.
/// </summary>
public interface IEditorTargets
{
	#region Methods
	/// <summary>
	/// Returns the place to show in a file and forgets it; <c>null</c> when there is none.
	/// </summary>
	EditorTargetBase? Take(Guid fileId);
	#endregion
}
