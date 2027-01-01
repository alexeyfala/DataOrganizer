using DataOrganizer.UI.Dto;

namespace DataOrganizer.UI.Messages.Documents;

/// <summary>
/// Notification raised to show the content search in the main window.
/// </summary>
/// <param name="Selected">Text to search for; <c>null</c> keeps the one in the search box.</param>
internal sealed record ShowContentSearchMessage(SelectedText? Selected);
