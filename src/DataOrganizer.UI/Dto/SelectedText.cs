using System;

namespace DataOrganizer.UI.Dto;

/// <summary>
/// Text selected in an editor.
/// </summary>
/// <param name="Text">The selected text.</param>
/// <param name="FileId">Identifier of the file that holds the text; <c>null</c> for a text of no file.</param>
internal sealed record SelectedText(string Text, Guid? FileId);
