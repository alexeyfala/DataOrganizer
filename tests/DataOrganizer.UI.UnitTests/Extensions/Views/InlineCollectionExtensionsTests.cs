using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Extensions.Views;

namespace DataOrganizer.UI.UnitTests.Extensions.Views;

/// <summary>
/// Tests of <see cref="InlineCollectionExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class InlineCollectionExtensionsTests
{
	#region Data
	/// <summary>
	/// Address of the links, 11 characters long.
	/// </summary>
	private const string Address = "https://a.b";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="InlineCollectionExtensions.FindShownPlace" />: a piece keeps its place before the links and moves by their
	/// length after them, and a link that it touches is taken whole.
	/// </summary>
	[TestCase(0, 3, 0, 3)]
	[TestCase(4, 11, 4, 1)]
	[TestCase(7, 2, 4, 1)]
	[TestCase(2, 4, 2, 3)]
	[TestCase(14, 3, 4, 3)]
	[TestCase(15, 4, 5, 4)]
	[TestCase(31, 3, 11, 3)]
	[AvaloniaTest]
	public void FindShownPlace_Counts_A_Link_As_One_Position(
		int start,
		int length,
		int shownStart,
		int shownLength)
	{
		// Arrange
		InlineCollection sut = CreateInlines();

		// Act
		TextPlace shown = sut.FindShownPlace(new(start, length));

		// Assert
		shown
			.Should()
			.Be(new TextPlace(shownStart, shownLength));
	}

	/// <summary>
	/// <see cref="InlineCollectionExtensions.GetText(InlineCollection, int, int)" />: a selected link gives its address, and the
	/// text around it only the selected part.
	/// </summary>
	[TestCase(0, 14, "see https://a.b or https://a.b end")]
	[TestCase(2, 5, "e https://a.b")]
	[TestCase(5, 9, " or ")]
	[TestCase(11, 14, "end")]
	[TestCase(4, 4, "")]
	[AvaloniaTest]
	public void GetText_Writes_A_Link_As_Its_Address(
		int start,
		int end,
		string expected)
	{
		// Arrange
		InlineCollection sut = CreateInlines();

		// Act
		string text = sut.GetText(start, end);

		// Assert
		text
			.Should()
			.Be(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the content of <c>see https://a.b or https://a.b end</c>: 34 characters shown in 14 positions.
	/// </summary>
	private static InlineCollection CreateInlines()
	{
		return
		[
			new Run("see "),
			CreateLink(),
			new Run(" or "),
			CreateLink(),
			new Run(" end")
		];
	}

	/// <summary>
	/// Creates a link that shows <see cref="Address" />.
	/// </summary>
	private static InlineUIContainer CreateLink()
	{
		return new()
		{
			Child = new HyperlinkButton
			{
				Content = Address
			}
		};
	}
	#endregion
}
