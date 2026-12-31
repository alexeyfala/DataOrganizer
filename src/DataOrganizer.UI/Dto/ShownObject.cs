using System.Collections.Generic;

namespace DataOrganizer.UI.Dto;

/// <summary>
/// Object to show in the tree.
/// </summary>
/// <param name="Path">Items from the top of the tree to the object; the last one is the object.</param>
/// <param name="NotePlace">Piece of its note to open the note at; <c>null</c> keeps the note closed.</param>
internal sealed record ShownObject(IReadOnlyList<object> Path, TextPlace? NotePlace);
