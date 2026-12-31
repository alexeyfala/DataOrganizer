using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Interfaces;
using System;
using System.Collections.Generic;

namespace DataOrganizer.Documents.Editor.Services;

/// <inheritdoc cref="IEditorTargets" />
internal sealed class EditorTargetStore : IEditorTargetRecorder, IEditorTargets
{
	#region Data
	/// <summary>
	/// Places to show by the identifier of the file.
	/// </summary>
	private readonly Dictionary<Guid, EditorTargetBase> _targets = [];
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Set(Guid fileId, EditorTargetBase target) => _targets[fileId] = target;

	/// <inheritdoc />
	public EditorTargetBase? Take(Guid fileId) => _targets.Remove(fileId, out EditorTargetBase? target) ? target : null;
	#endregion
}
