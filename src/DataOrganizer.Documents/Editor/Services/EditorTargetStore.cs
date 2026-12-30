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
	private readonly Dictionary<Guid, TextTarget> _targets = [];
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Set(Guid fileId, TextTarget target) => _targets[fileId] = target;

	/// <inheritdoc />
	public TextTarget? Take(Guid fileId) => _targets.Remove(fileId, out TextTarget? target) ? target : null;
	#endregion
}
