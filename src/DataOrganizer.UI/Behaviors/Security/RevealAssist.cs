using Avalonia;
using Avalonia.Controls;

namespace DataOrganizer.UI.Behaviors.Security;

/// <summary>
/// Marks a secret the user has revealed on the screen; the elements inside the marked one inherit the mark.
/// </summary>
internal static class RevealAssist
{
	#region Styled Properties
	/// <summary>
	/// Identifies the attached property that is <c>true</c> while the secret is revealed.
	/// </summary>
	public static readonly AttachedProperty<bool> IsRevealedProperty = AvaloniaProperty
		.RegisterAttached<Control, bool>(
			name: "IsRevealed",
			ownerType: typeof(RevealAssist),
			inherits: true);
	#endregion

	#region Methods
	/// <summary>
	/// Returns whether the secret of <paramref name="control" /> is revealed.
	/// </summary>
	public static bool GetIsRevealed(Control control) => control.GetValue(IsRevealedProperty);

	/// <summary>
	/// Sets whether the secret of <paramref name="control" /> is revealed.
	/// </summary>
	public static void SetIsRevealed(Control control, bool value) => control.SetValue(IsRevealedProperty, value);
	#endregion
}
