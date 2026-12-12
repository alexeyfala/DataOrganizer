namespace DataOrganizer.UI.Dto;

/// <summary>
/// Item of a list that a container is built for.
/// </summary>
/// <param name="Index">Index of the item in the list.</param>
/// <param name="Item">The item.</param>
internal readonly record struct RealizedItem(int Index, object? Item);
