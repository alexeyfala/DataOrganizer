using AwesomeAssertions;
using DataOrganizer.UI.Helpers.Views;

namespace DataOrganizer.UI.UnitTests.Helpers.Views;

/// <summary>
/// Tests of <see cref="ViewLengthHelper" /> type.
/// </summary>
[TestFixture]
internal sealed class ViewLengthHelperTests
{
	#region Methods
	/// <summary>
	/// <see cref="ViewLengthHelper.IsUsable" />: a length that is not above zero or is not finite cannot size a view.
	/// </summary>
	[TestCase(0.0)]
	[TestCase(-10.0)]
	[TestCase(double.PositiveInfinity)]
	[TestCase(double.NaN)]
	public void IsUsable_Refuses_A_Length_That_Cannot_Size_A_View(double length)
	{
		// Act
		bool result = ViewLengthHelper.IsUsable(length);

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ViewLengthHelper.IsUsable" />: a finite length above zero sizes a view.
	/// </summary>
	[TestCase(0.5)]
	[TestCase(300.0)]
	public void IsUsable_Takes_A_Finite_Length_Above_Zero(double length)
	{
		// Act
		bool result = ViewLengthHelper.IsUsable(length);

		// Assert
		result
			.Should()
			.BeTrue();
	}
	#endregion
}
