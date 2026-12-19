namespace DataOrganizer.UI.UnitTests.Guards.TestHelpers.Dto;

/// <summary>
/// What names a control for UI Automation: the name its peer gives and its tip.
/// </summary>
/// <param name="Name">Name the automation peer of the control gives.</param>
/// <param name="Tip">Tip of the control.</param>
internal sealed record AutomationLabel(string? Name, object? Tip);
