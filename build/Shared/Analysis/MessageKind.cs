namespace DataOrganizer.Build;

/// <summary>
/// One kind of message of a rule, with the places that report it.
/// </summary>
/// <param name="Message">The message, with the names that differ between the places hidden.</param>
/// <param name="Places">Places of the findings, sorted by file and line.</param>
internal sealed record MessageKind(string Message, IReadOnlyList<Place> Places);
