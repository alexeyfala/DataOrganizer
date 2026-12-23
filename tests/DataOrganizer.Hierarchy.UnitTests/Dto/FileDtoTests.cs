using AwesomeAssertions;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;

namespace DataOrganizer.Hierarchy.UnitTests.Dto;

/// <summary>
/// Tests of <see cref="FileDto" /> type.
/// </summary>
[TestFixture]
internal sealed class FileDtoTests
{
	#region Methods
	/// <summary>
	/// <see cref="FileDto.IsOpened" />: a file is open while it is edited or executed.
	/// </summary>
	[TestCase(false, false, false)]
	[TestCase(false, true, true)]
	[TestCase(true, false, true)]
	public void IsOpened_Tells_Whether_The_File_Is_Edited_Or_Executed(
		bool isEditing,
		bool isExecuting,
		bool expected)
	{
		// Arrange
		FileDto sut = ItemDtoFactory.CreateFileDto(isEditing: isEditing, isExecuting: isExecuting);

		// Act
		bool result = sut.IsOpened();

		// Assert
		result
			.Should()
			.Be(expected);
	}
	#endregion
}
