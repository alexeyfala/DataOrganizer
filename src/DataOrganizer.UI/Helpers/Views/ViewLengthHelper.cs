namespace DataOrganizer.UI.Helpers.Views;

/// <summary>
/// Checks the widths and heights of views that come from stored settings.
/// </summary>
internal static class ViewLengthHelper
{
	#region Methods
	/// <summary>
	/// Returns <c>true</c> when <paramref name="length" /> can size a view: finite and above zero.
	/// </summary>
	public static bool IsUsable(double length) => double.IsFinite(length) && length > 0.0;
	#endregion
}
