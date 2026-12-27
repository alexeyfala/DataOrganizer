using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.Workflows.HierarchyScenarios.Messages;

/// <summary>
/// Notification raised when an object has left the tree and the database together with everything it held.
/// </summary>
/// <param name="Item">The deleted object.</param>
public sealed record ObjectDeletedMessage(ExplorerItemDtoBase Item);
