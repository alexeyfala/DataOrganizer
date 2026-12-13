using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.Controls.Virtualization;
using DataOrganizer.UI.UnitTests.Controls.Virtualization.TestHelpers.Dto;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.Controls.Virtualization;

/// <summary>
/// Tests of <see cref="ContainerPool" /> type.
/// </summary>
[TestFixture]
internal sealed class ContainerPoolTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContainerPool.TakeSpares" />: every spare of every recycle key goes out of the pool and cannot come back,
	/// while a container in use still can.
	/// </summary>
	[AvaloniaTest]
	public void TakeSpares_Gives_Every_Spare_And_Keeps_The_Containers_In_Use()
	{
		// Arrange
		Border sized = new();

		Border record = new();

		Border inUse = new();

		ContainerPool sut = new();

		sut.Register(sized, typeof(SizedItem));

		sut.Register(record, typeof(ValueRecord));

		sut.Register(inUse, typeof(SizedItem));

		_ = sut.TryReturn(sized);

		_ = sut.TryReturn(record);

		// Act
		IReadOnlyList<Control> spares = sut.TakeSpares();

		// Assert
		spares
			.Should()
			.HaveCount(2)
			.And
			.Contain(sized)
			.And
			.Contain(record);

		sut.TryTake(typeof(SizedItem), out _)
			.Should()
			.BeFalse();

		sut.TryReturn(sized)
			.Should()
			.BeFalse();

		sut.TryReturn(inUse)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContainerPool.TryReturn" />: a container that was not made for a recycle key does not go to the pool.
	/// </summary>
	[AvaloniaTest]
	public void TryReturn_Refuses_A_Container_Without_A_Recycle_Key()
	{
		// Arrange
		ContainerPool sut = new();

		// Act
		bool isReturned = sut.TryReturn(new Border());

		// Assert
		isReturned
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ContainerPool.TryTake" />: a pool that holds no spare of a recycle key gives nothing.
	/// </summary>
	[AvaloniaTest]
	public void TryTake_Finds_Nothing_In_An_Empty_Pool()
	{
		// Arrange
		Border container = new();

		ContainerPool sut = new();

		sut.Register(container, typeof(SizedItem));

		// Act
		bool isTaken = sut.TryTake(typeof(SizedItem), out Control? taken);

		// Assert
		isTaken
			.Should()
			.BeFalse();

		taken
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="ContainerPool.TryTake" />: a recycle key gives back a spare made for it, not one of another key.
	/// </summary>
	[AvaloniaTest]
	public void TryTake_Gives_A_Spare_Of_The_Recycle_Key()
	{
		// Arrange
		Border sized = new();

		Border record = new();

		ContainerPool sut = new();

		sut.Register(sized, typeof(SizedItem));

		sut.Register(record, typeof(ValueRecord));

		_ = sut.TryReturn(record);

		// Returned last, so a pool that ignored the key would give it.
		_ = sut.TryReturn(sized);

		// Act
		bool isTaken = sut.TryTake(typeof(ValueRecord), out Control? taken);

		// Assert
		isTaken
			.Should()
			.BeTrue();

		taken
			.Should()
			.BeSameAs(record);
	}

	/// <summary>
	/// <see cref="ContainerPool.TryTake" />: a spare goes out of the pool once.
	/// </summary>
	[AvaloniaTest]
	public void TryTake_Gives_A_Spare_Once()
	{
		// Arrange
		Border container = new();

		ContainerPool sut = new();

		sut.Register(container, typeof(SizedItem));

		_ = sut.TryReturn(container);

		_ = sut.TryTake(typeof(SizedItem), out _);

		// Act
		bool isTaken = sut.TryTake(typeof(SizedItem), out _);

		// Assert
		isTaken
			.Should()
			.BeFalse();
	}
	#endregion
}
