using System;

namespace DataOrganizer.Documents.Notes.Messages;

/// <summary>
/// Notification raised when an edit of the note of an object of the tree is stored.
/// </summary>
/// <param name="ItemId">Id of the object.</param>
public sealed record NoteEditedMessage(Guid ItemId);
