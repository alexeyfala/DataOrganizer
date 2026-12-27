using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using System;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Presses the keys that show the content search.
/// </summary>
internal static class ContentSearchKeysExtensions
{
	#region Methods
	/// <summary>
	/// Presses the keys that show the content search on the running system.
	/// </summary>
	public static void PressContentSearchKeys(this TopLevel topLevel)
	{
		topLevel.KeyPressQwerty(
			PhysicalKey.F,
			RawInputModifiers.Shift | (OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control));
	}
	#endregion
}
