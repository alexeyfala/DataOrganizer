using AwesomeAssertions;
using DataOrganizer.Shared.Extensions;
using System;

namespace DataOrganizer.Shared.UnitTests.Extensions;

/// <summary>
/// Tests of <see cref="GenericExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class GenericExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="GenericExtensions.CopyPropertiesTo{T}(T, T)" />: copies all writable properties from source to target of the same type.
	/// </summary>
	[Test]
	public void CopyPropertiesTo_Same_Type_Copies_All_Writable_Properties()
	{
		// Arrange
		Source source = new() { Name = "alpha", Number = 42, Note = "note" };

		Source target = new() { Name = "old", Number = 0, Note = "old" };

		// Act
		source.CopyPropertiesTo(target);

		// Assert
		target
			.Should()
			.BeEquivalentTo(source);
	}

	/// <summary>
	/// <see cref="GenericExtensions.CopyPropertiesTo{T}(T, T)" />: does nothing and does not throw when the source is null.
	/// </summary>
	[Test]
	public void CopyPropertiesTo_Same_Type_Does_Nothing_When_Source_Is_Null()
	{
		// Arrange
		Source? source = null;

		Source target = new() { Name = "kept", Number = 1, Note = "kept" };

		// Act
		Action act = () => source!.CopyPropertiesTo(target);

		// Assert
		act
			.Should()
			.NotThrow();

		target.Name
			.Should()
			.Be("kept");
	}

	/// <summary>
	/// <see cref="GenericExtensions.CopyPropertiesTo{T}(T, T)" />: does nothing and does not throw when the target is null.
	/// </summary>
	[Test]
	public void CopyPropertiesTo_Same_Type_Does_Nothing_When_Target_Is_Null()
	{
		// Arrange
		Source source = new() { Name = "alpha", Number = 1, Note = "n" };

		Source? target = null;

		// Act
		Action act = () => source.CopyPropertiesTo(target!);

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="GenericExtensions.CopyPropertiesTo{T}(T, T)" />: a read-only property is passed over, and the writable
	/// ones are copied.
	/// </summary>
	[Test]
	public void CopyPropertiesTo_Same_Type_Skips_Read_Only_Properties()
	{
		// Arrange
		PartlyWritable source = new() { Name = "alpha" };

		PartlyWritable target = new();

		// Act
		source.CopyPropertiesTo(target);

		// Assert
		target.Name
			.Should()
			.Be("alpha");
	}

	/// <summary>
	/// <see cref="GenericExtensions.IsNotDefault{T}" />: a value other than the default of its type is not the default.
	/// </summary>
	[TestCase(0, ExpectedResult = false)]
	[TestCase(5, ExpectedResult = true)]
	public bool IsNotDefault_Tells_A_Value_From_The_Default(int value)
	{
		return value.IsNotDefault();
	}

	/// <summary>
	/// <see cref="GenericExtensions.ToEnumerable{T}(T, T[])" />: the value comes first, and the others follow in their order.
	/// </summary>
	[Test]
	public void ToEnumerable_Puts_The_Value_Before_The_Others()
	{
		// Act
		int[] result = [.. 1.ToEnumerable(2, 3)];

		// Assert
		result
			.Should()
			.Equal(1, 2, 3);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Object with a writable property and a read-only one, which a copy passes over.
	/// </summary>
	private sealed class PartlyWritable
	{
		/// <summary>
		/// Writable name.
		/// </summary>
		public string? Name { get; set; }

		/// <summary>
		/// Read-only stamp.
		/// </summary>
		public string Stamp { get; } = "fixed";
	}

	/// <summary>
	/// Object with writable properties of different types.
	/// </summary>
	private sealed class Source
	{
		/// <summary>
		/// Writable name.
		/// </summary>
		public string? Name { get; set; }

		/// <summary>
		/// Writable note.
		/// </summary>
		public string? Note { get; set; }

		/// <summary>
		/// Writable number.
		/// </summary>
		public int Number { get; set; }
	}
	#endregion
}
