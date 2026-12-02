using Avalonia.Automation;
using Avalonia.Automation.Peers;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// Automation peer of a <see cref="NamedTextBlock" />: a text named by its automation name, or by the text without one.
/// </summary>
internal sealed class NamedTextBlockAutomationPeer : TextBlockAutomationPeer
{
	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NamedTextBlockAutomationPeer" /> class.
	/// </summary>
	public NamedTextBlockAutomationPeer(NamedTextBlock owner)
		: base(owner)
	{
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override string? GetNameCore()
	{
		// The peer of a plain text block names it by its text alone.
		return AutomationProperties.GetName(Owner) is { Length: > 0 } name
			? name
			: base.GetNameCore();
	}
	#endregion
}
