using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Material.Ripple;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that the style which turns off the ripple of the rows still reaches into their Material templates.
/// </summary>
[TestFixture]
internal sealed class RowRippleTests
{
	#region Methods
	/// <summary>
	/// <see cref="RippleEffect.IsAllowedRaiseRipple" />: a press on a row of a list, a drop-down list or a tree raises no
	/// ripple.
	/// </summary>
	[TestCase(typeof(ComboBoxItem))]
	[TestCase(typeof(ListBoxItem))]
	[TestCase(typeof(TreeViewItem))]
	[AvaloniaTest]
	public void IsAllowedRaiseRipple_Is_Off_In_A_Row(Type rowType)
	{
		// Arrange
		Control row = (Control)Activator.CreateInstance(rowType)!;

		// Act
		HeadlessWindow.Show(row);

		// The expander of a tree row is a button with a ripple of its own, which stays.
		RippleEffect[] ripples = [.. row
			.GetVisualDescendants()
			.OfType<RippleEffect>()
			.Where(x => x.TemplatedParent == row)];

		// Assert
		ripples.Select(static x => x.IsAllowedRaiseRipple)
			.Should()
			.Equal(false);
	}
	#endregion
}
