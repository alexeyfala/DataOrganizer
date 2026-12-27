using System;

namespace DataOrganizer.Documents.FileContents.Messages;

/// <summary>
/// Notification raised when an edit of the contents of a file is written; it comes on the thread of the write.
/// </summary>
/// <param name="FileId">Identifier of the file.</param>
public sealed record FileContentsEditedMessage(Guid FileId);
