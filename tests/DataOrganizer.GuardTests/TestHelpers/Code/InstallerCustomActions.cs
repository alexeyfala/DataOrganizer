using Microsoft.CodeAnalysis;
using System;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Tells the custom actions of the installer, which Windows Installer calls from outside the code.
/// </summary>
internal static class InstallerCustomActions
{
	#region Data
	/// <summary>
	/// Name of the attribute of a custom action; the compilation lacks its library, so only the name tells it.
	/// </summary>
	private const string AttributeName = "CustomAction";
	#endregion

	#region Methods
	/// <summary>
	/// Tells whether a method is a custom action: it carries the attribute of one.
	/// </summary>
	public static bool IsCustomAction(IMethodSymbol method)
	{
		return method
			.GetAttributes()
			.Any(static x => x.AttributeClass?.Name.StartsWith(AttributeName, StringComparison.Ordinal) == true);
	}
	#endregion
}
