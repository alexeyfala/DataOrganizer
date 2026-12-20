using AwesomeAssertions;
using DataOrganizer.Security.Helpers;
using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace DataOrganizer.Security.UnitTests.Helpers;

/// <summary>
/// Tests of <see cref="Argon2Settings" /> type.
/// </summary>
[TestFixture]
internal sealed class Argon2SettingsTests
{
	#region Methods
	/// <summary>
	/// <see cref="Argon2Settings.Read" />: values right at the supported bounds are read as they are.
	/// </summary>
	[TestCase(8192u, 1, Description = "The lowest supported cost")]
	[TestCase(524288u, 4, Description = "The highest supported cost")]
	public void Read_Accepts_The_Supported_Bounds(uint memorySize, byte numberOfPasses)
	{
		// Arrange
		byte[] header = new byte[Argon2Settings.HeaderSize];

		BinaryPrimitives.WriteUInt32LittleEndian(header, memorySize);

		header[4] = numberOfPasses;

		header[5] = 1;

		// Act
		Argon2Settings result = Argon2Settings.Read(header);

		// Assert
		result
			.Should()
			.Be(new Argon2Settings
			{
				DegreeOfParallelism = 1,
				MemorySize = (int)memorySize,
				NumberOfPasses = numberOfPasses
			});
	}

	/// <summary>
	/// <see cref="Argon2Settings.Read" />: a layout shorter than the written one is refused.
	/// </summary>
	[Test]
	public void Read_Rejects_A_Truncated_Layout()
	{
		// Arrange
		byte[] header = new byte[Argon2Settings.HeaderSize - 1];

		// Act
		Action act = () => Argon2Settings.Read(header);

		// Assert
		act
			.Should()
			.ThrowExactly<CryptographicException>();
	}

	/// <summary>
	/// <see cref="Argon2Settings.Read" />: values steering an allocation are bounded.
	/// </summary>
	[TestCase(0u, 3, 1, Description = "No memory at all")]
	[TestCase(1024u, 3, 1, Description = "Less memory than supported")]
	[TestCase(uint.MaxValue, 3, 1, Description = "More memory than supported")]
	[TestCase(1048576u, 3, 1, Description = "A gibibyte, past the supported ceiling")]
	[TestCase(65536u, 0, 1, Description = "No pass at all")]
	[TestCase(65536u, 5, 1, Description = "One pass more than supported")]
	[TestCase(65536u, 255, 1, Description = "More passes than supported")]
	[TestCase(65536u, 3, 0, Description = "No lane at all")]
	[TestCase(65536u, 3, 2, Description = "More lanes than the algorithm runs")]
	[TestCase(65536u, 3, 255, Description = "More lanes than supported")]
	public void Read_Rejects_Unsupported_Values(
		uint memorySize,
		byte numberOfPasses,
		byte degreeOfParallelism)
	{
		// Arrange
		byte[] header = new byte[Argon2Settings.HeaderSize];

		BinaryPrimitives.WriteUInt32LittleEndian(header, memorySize);

		header[4] = numberOfPasses;

		header[5] = degreeOfParallelism;

		// Act
		Action act = () => Argon2Settings.Read(header);

		// Assert
		act
			.Should()
			.ThrowExactly<CryptographicException>();
	}

	/// <summary>
	/// <see cref="Argon2Settings.Read" />: the written values come back unchanged.
	/// </summary>
	[Test]
	public void Read_Returns_The_Written_Values()
	{
		// Arrange
		Argon2Settings settings = Argon2Settings.Current;

		byte[] header = new byte[Argon2Settings.HeaderSize];

		// Act
		settings.Write(header);

		// Assert
		Argon2Settings
			.Read(header)
			.Should()
			.Be(settings);
	}
	#endregion
}
