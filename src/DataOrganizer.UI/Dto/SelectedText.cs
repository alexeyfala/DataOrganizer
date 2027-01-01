using System;

namespace DataOrganizer.UI.Dto;

/// <summary>
/// Text selected in an editor or a note.
/// </summary>
/// <param name="Text">The selected text.</param>
/// <param name="ObjectId">
/// Identifier of the object whose contents or note hold the text; <c>null</c> for a text of no object.
/// </param>
internal sealed record SelectedText(string Text, Guid? ObjectId);
