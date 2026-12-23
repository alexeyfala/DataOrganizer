using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using System;
using System.Globalization;

namespace DataOrganizer.GuardTests.TestHelpers;

/// <summary>
/// The order in which the Sort Lines command of Visual Studio (Shift+Alt+L, Shift+Alt+S) puts lines.
/// </summary>
internal static class VisualStudioLineOrder
{
	#region Data
	/// <summary>
	/// The comparison of the command under the en-US culture of Visual Studio.
	/// </summary>
	private static readonly StringComparer Comparer = StringComparer.Create(CultureInfo.GetCultureInfo("en-US"), ignoreCase: true);
	#endregion

	#region Methods
	/// <summary>
	/// Compares two lines given without their indent: below zero when Visual Studio puts the first above the second,
	/// above zero when below, zero when it keeps their order.
	/// </summary>
	public static int Compare(string x, string y) => Comparer.Compare(x, y);

	/// <summary>
	/// Tells whether Visual Studio puts the second of two neighbours above the first.
	/// </summary>
	public static bool IsMisplaced(SyntaxNeighbours neighbours) => Compare(neighbours.Previous.ToString(), neighbours.Next.ToString()) > 0;
	#endregion
}
