using AvaloniaEdit.Document;
using AvaloniaEdit.Folding;
using AwesomeAssertions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Fakes;
using DataOrganizer.UI.Controls.Text;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Text;

/// <summary>
/// Tests of <see cref="DocumentFoldingAdapter" /> type.
/// </summary>
[TestFixture]
internal sealed class DocumentFoldingAdapterTests
{
	#region Methods
	/// <summary>
	/// <see cref="DocumentFoldingAdapter.CreateNewFoldings" />: each block of the text reaches the document with its bounds
	/// and its name, and starts unfolded.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_The_Bounds_And_The_Name_Of_Each_Block()
	{
		// Arrange
		DocumentFoldingAdapter sut = new(new CompositeFoldingStrategy(new FixedFoldingStrategy(new TextFolding
		{
			EndOffset = 3,
			Name = "block",
			StartOffset = 1
		})));

		// Act
		IEnumerable<NewFolding> foldings = sut.CreateNewFoldings(new TextDocument("a\nb\nc"), out _);

		// Assert
		foldings.Select(static x => x.StartOffset)
			.Should()
			.Equal(1);

		foldings.Select(static x => x.EndOffset)
			.Should()
			.Equal(3);

		foldings.Select(static x => x.Name)
			.Should()
			.Equal("block");

		foldings.Select(static x => x.DefaultClosed)
			.Should()
			.Equal(false);
	}

	/// <summary>
	/// <see cref="DocumentFoldingAdapter.CreateNewFoldings" />: the ways read any text, so there is no error to report.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Reports_No_Error()
	{
		// Arrange
		DocumentFoldingAdapter sut = new(new CompositeFoldingStrategy(new FixedFoldingStrategy(new TextFolding
		{
			EndOffset = 3,
			StartOffset = 1
		})));

		// Act
		sut.CreateNewFoldings(new TextDocument("a\nb\nc"), out int firstErrorOffset);

		// Assert
		firstErrorOffset
			.Should()
			.Be(-1);
	}
	#endregion
}
