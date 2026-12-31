using Avalonia.Controls.Primitives;
using System;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// A toggle button whose state comes from its binding alone: a click only runs the command, which may refuse.
/// </summary>
internal sealed class BoundToggleButton : ToggleButton
{
	#region Properties
	/// <inheritdoc />
	protected override Type StyleKeyOverride { get; } = typeof(ToggleButton);
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void Toggle()
	{
		// A state set here would stay after a refusal: the bound value has not changed, so the binding gives nothing back.
	}
	#endregion
}
