using DataOrganizer.Documents.Editor.Dto;
using System;

namespace DataOrganizer.Documents.Editor.Interfaces;

/// <summary>
/// Keeps the places to show in the files of the built-in editor until <see cref="IEditorTargets" /> gives them out.
/// </summary>
internal interface IEditorTargetRecorder
{
	#region Methods
	/// <summary>
	/// Keeps the place to show in a file instead of the one kept before.
	/// </summary>
	void Set(Guid fileId, EditorTargetBase target);
	#endregion
}
