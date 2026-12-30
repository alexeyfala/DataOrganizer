using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.Documents.Editor.Messages;

/// <summary>
/// Notification raised to show a file in the built-in editor at its place in <see cref="IEditorTargets" />.
/// </summary>
/// <param name="File">File to show.</param>
public sealed record OpenAtTargetMessage(FileDto File);
