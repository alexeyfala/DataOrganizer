using System.Drawing;

namespace DataOrganizer.Infrastructure.Settings.Dto;

/// <summary>
/// Persisted settings of <c>ConsoleWindow</c>; a new instance holds the defaults of a console without stored settings.
/// </summary>
public sealed class ConsoleWindowSettings : WindowPlacementSettings
{
	#region Properties
	/// <summary>
	/// Font size of the console text.
	/// </summary>
	public double FontSize { get; init; } = 9.5;

	/// <inheritdoc />
	public override bool IsTopmost { get; init; } = true;

	/// <inheritdoc />
	public override Size Size { get; init; } = new(369, 450);

	/// <summary>
	/// <c>True</c> when long lines are wrapped.
	/// </summary>
	public bool WordWrap { get; init; } = true;
	#endregion
}
