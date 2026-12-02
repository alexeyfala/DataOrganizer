using Avalonia.Automation.Peers;
using Avalonia.Controls;
using System;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// A text block that UI Automation knows by <see cref="Avalonia.Automation.AutomationProperties.NameProperty" /> when it
/// is set, by its text otherwise.
/// </summary>
internal sealed class NamedTextBlock : TextBlock
{
	#region Properties
	/// <inheritdoc />
	protected override Type StyleKeyOverride { get; } = typeof(TextBlock);
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override AutomationPeer OnCreateAutomationPeer() => new NamedTextBlockAutomationPeer(this);
	#endregion
}
