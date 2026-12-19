using Avalonia.Controls;

namespace DataOrganizer.UI.Dto;

/// <summary>
/// Container of a list held at a place of the screen.
/// </summary>
/// <param name="Container">The container.</param>
/// <param name="Top">Top the container is held at, against the top of the list.</param>
internal readonly record struct HeldContainer(Control Container, double Top);
