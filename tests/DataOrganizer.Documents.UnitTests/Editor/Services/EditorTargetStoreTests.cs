using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using System;

namespace DataOrganizer.Documents.UnitTests.Editor.Services;

/// <summary>
/// Tests of <see cref="EditorTargetStore" /> type.
/// </summary>
[TestFixture]
internal sealed class EditorTargetStoreTests
{
	#region Methods
	/// <summary>
	/// <see cref="EditorTargetStore.Take" />: each file gives back the last place kept for it, and gives it once.
	/// </summary>
	[Test]
	public void Take_Gives_The_Last_Place_Of_The_File_Once()
	{
		// Arrange
		Guid fileId = Guid.NewGuid();

		TextTarget last = EditorTargetFactory.CreateTextTarget(TextQueryFactory.CreateTextQuery(), offset: 2);

		EditorTargetStore sut = new();

		sut.Set(fileId, last with { Offset = 1 });

		sut.Set(fileId, last);

		sut.Set(Guid.NewGuid(), last with { Offset = 3 });

		// Act
		EditorTargetBase? first = sut.Take(fileId);

		EditorTargetBase? second = sut.Take(fileId);

		// Assert
		first
			.Should()
			.Be(last);

		second
			.Should()
			.BeNull();
	}
	#endregion
}
