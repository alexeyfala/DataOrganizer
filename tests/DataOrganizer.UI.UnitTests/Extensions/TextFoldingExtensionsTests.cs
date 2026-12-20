using AvaloniaEdit.Folding;
using AwesomeAssertions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.UI.Extensions;

namespace DataOrganizer.UI.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="TextFoldingExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class TextFoldingExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="TextFoldingExtensions.ToNewFolding" />: the block of the engine has the bounds and the name of the block
	/// of the text, and starts unfolded.
	/// </summary>
	[Test]
	public void ToNewFolding_Keeps_The_Bounds_And_The_Name()
	{
		// Arrange
		TextFolding folding = new()
		{
			EndOffset = 3,
			Name = "block",
			StartOffset = 1
		};

		// Act
		NewFolding result = folding.ToNewFolding();

		// Assert
		result.StartOffset
			.Should()
			.Be(1);

		result.EndOffset
			.Should()
			.Be(3);

		result.Name
			.Should()
			.Be("block");

		result.DefaultClosed
			.Should()
			.BeFalse();
	}
	#endregion
}
