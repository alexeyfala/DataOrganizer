namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A setting of XAML Styler a guard checks: its value in the settings file and the value the guard supports.
/// </summary>
internal sealed record SettingCheck
{
	#region Properties
	/// <summary>
	/// Key of the setting in the settings file.
	/// </summary>
	public required string Key { get; init; }

	/// <summary>
	/// Value the guard checks the markup by.
	/// </summary>
	public required object Supported { get; init; }

	/// <summary>
	/// Value of the setting in the settings file.
	/// </summary>
	public required object Value { get; init; }
	#endregion
}
