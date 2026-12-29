using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace DataOrganizer.UI.UnitTests.TestHelpers.Factories;

/// <summary>
/// Factory methods that build popups.
/// </summary>
internal static class PopupFactory
{
	#region Methods
	/// <summary>
	/// Creates a closed popup of a fixed size that the pointer hits everywhere, around <paramref name="content" />.
	/// </summary>
	public static Popup CreatePopup(Control? content = null)
	{
		return new()
		{
			Child = new Border
			{
				Background = Brushes.Transparent,
				Child = content,
				Height = 50.0,
				Width = 100.0
			}
		};
	}
	#endregion
}
