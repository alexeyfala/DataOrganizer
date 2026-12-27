using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DataOrganizer.GuardTests.Guards.Solution;

/// <summary>
/// Guards that the icon files of the application are made from the current SVG of the logo, in the blocks macOS reads.
/// </summary>
[Guard]
[TestFixture]
internal sealed class AppIconSourceHashTests
{
	#region Data
	/// <summary>
	/// Start of the tEXt chunk in which the icon generator writes the SHA-256 of the SVG: the keyword and its null
	/// separator.
	/// </summary>
	private const string HashPrefix = "Source SHA-256\0";

	/// <summary>
	/// Icon of the macOS bundle, relative to the repository root.
	/// </summary>
	private const string IcnsFilePath = "src/DataOrganizer.MacOS/Logo.icns";

	/// <summary>
	/// Windows icon of the application, relative to the repository root.
	/// </summary>
	private const string IcoFilePath = "src/DataOrganizer.UI/Assets/Logo.ico";

	/// <summary>
	/// Raster icon of the AppImage, relative to the repository root.
	/// </summary>
	private const string PngFilePath = "src/DataOrganizer.UI/Assets/Logo.256.png";

	/// <summary>
	/// SVG of the logo, which the icons are made from, relative to the repository root.
	/// </summary>
	private const string SvgFilePath = "src/DataOrganizer.UI/Assets/Logo.svg";

	/// <summary>
	/// Block types of an .icns whose PNG macOS reads: the ones Apple's iconutil writes PNG into. The PNG of icp4 and icp5
	/// macOS draws as noise.
	/// </summary>
	private static readonly string[] MacOSPngBlockTypes = ["ic07", "ic08", "ic09", "ic10", "ic11", "ic12", "ic13", "ic14"];

	/// <summary>
	/// First bytes of a PNG image.
	/// </summary>
	private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
	#endregion

	#region Methods
	/// <summary>
	/// The macOS icon holds its images only in block types whose PNG macOS reads.
	/// </summary>
	[Test]
	public void App_Icon_For_MacOS_Holds_Only_Block_Types_That_MacOS_Reads_As_Png()
	{
		// Arrange
		string[] places = [.. MacOSPngBlockTypes.Select(static x => $"{IcnsFilePath}, {x}")];

		// Act
		string[] violations =
		[
			.. EnumerateIcnsImages()
				.Select(static x => x.Place)
				.Where(x => !places.Contains(x))
		];

		// Assert
		violations
			.Should()
			.HaveCount(0, "macOS draws the PNG of other block types, such as icp4 and icp5, as noise");
	}

	/// <summary>
	/// Every image of the icon files is a PNG that carries the SHA-256 of the current SVG.
	/// </summary>
	[Test]
	public void App_Icon_Images_Carry_The_Hash_Of_The_Current_Svg()
	{
		// Arrange
		string hash = Convert.ToHexStringLower(SHA256.HashData(ReadBytes(SvgFilePath)));

		IconImage[] images = [
			new(PngFilePath, ReadBytes(PngFilePath)),
			.. EnumerateIcoImages(),
			.. EnumerateIcnsImages()];

		// Act
		string[] violations =
		[
			.. images
				.Where(x => ReadHash(x.Bytes) != hash)
				.Select(static x => $"{x.Place}: {ReadHash(x.Bytes)}")
		];

		// Assert
		violations
			.Should()
			.HaveCount(0, "the icon generator must make the icons again after a change of the SVG");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the images of the macOS icon, each placed by its file and its block type.
	/// </summary>
	private static IEnumerable<IconImage> EnumerateIcnsImages()
	{
		byte[] icns = ReadBytes(IcnsFilePath);

		// After the header of 8 bytes, blocks: the type, the length of the whole block (big-endian) and the image.
		int block = 8;

		while (block < icns.Length)
		{
			string place = $"{IcnsFilePath}, {Encoding.ASCII.GetString(icns, block, 4)}";

			int length = BinaryPrimitives.ReadInt32BigEndian(icns.AsSpan(block + 4));

			// A block shorter than its header would hold the walk in place.
			if (length < 8)
			{
				yield return new(place, []);

				yield break;
			}

			yield return new(place, icns[(block + 8)..(block + length)]);

			block += length;
		}
	}

	/// <summary>
	/// Enumerates the images of the Windows icon, each placed by its file and its number in the icon directory.
	/// </summary>
	private static IEnumerable<IconImage> EnumerateIcoImages()
	{
		byte[] ico = ReadBytes(IcoFilePath);

		// The number of images at offset 4, then an entry of 16 bytes for each, with the length and the offset of its
		// image at 8 and 12; all little-endian.
		int count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));

		for (int i = 0; i < count; i++)
		{
			int entry = 6 + (16 * i);

			int length = BinaryPrimitives.ReadInt32LittleEndian(ico.AsSpan(entry + 8));

			int offset = BinaryPrimitives.ReadInt32LittleEndian(ico.AsSpan(entry + 12));

			yield return new($"{IcoFilePath}, image {i + 1}", ico[offset..(offset + length)]);
		}
	}

	/// <summary>
	/// Reads a file of the repository.
	/// </summary>
	private static byte[] ReadBytes(string relativePath) => File.ReadAllBytes(Path.Combine(RepositoryFiles.LocateRoot(), relativePath));

	/// <summary>
	/// Reads the SHA-256 that a PNG image carries, or tells why there is none.
	/// </summary>
	private static string ReadHash(byte[] image)
	{
		if (!image.AsSpan().StartsWith(PngSignature))
		{
			return "not a PNG";
		}

		// After the signature, chunks: the length of the data (big-endian), the type, the data and the CRC.
		int chunk = PngSignature.Length;

		while (chunk + 8 <= image.Length)
		{
			int length = BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(chunk));

			string text = image.AsSpan(chunk + 4, 4).SequenceEqual("tEXt"u8) ? Encoding.Latin1.GetString(image, chunk + 8, length) : string.Empty;

			if (text.StartsWith(HashPrefix, StringComparison.Ordinal))
			{
				return text[HashPrefix.Length..];
			}

			chunk += length + 12;
		}

		return "no hash";
	}
	#endregion
}
