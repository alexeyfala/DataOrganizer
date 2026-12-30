using AwesomeAssertions;
using DataOrganizer.SystemIntegration.Clipboard.Helpers;
using DataOrganizer.SystemIntegration.Clipboard.Models;
using DataOrganizer.TestSupport.Common;

namespace DataOrganizer.SystemIntegration.UnitTests.Clipboard.Helpers;

/// <summary>
/// Tests of <see cref="ClipboardPayloadHasher" /> type.
/// </summary>
[TestFixture]
internal sealed class ClipboardPayloadHasherTests
{
	#region Data
	/// <summary>
	/// Path of the first item of a list of files.
	/// </summary>
	private static readonly string FirstItemPath = TestPath.Combine("a");

	/// <summary>
	/// Path of the second item of a list of files.
	/// </summary>
	private static readonly string SecondItemPath = TestPath.Combine("b");
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ClipboardPayloadHasher.HashFiles" />: same path as a folder vs a file hashes differently.
	/// </summary>
	[Test]
	public void HashFiles_Distinguishes_Folder_From_File()
	{
		// Arrange
		string path = TestPath.Combine("x");

		byte[] asFolder = ClipboardPayloadHasher.HashFiles([new ClipboardFileSystemEntry(path, IsFolder: true)]);

		byte[] asFile = ClipboardPayloadHasher.HashFiles([new ClipboardFileSystemEntry(path, IsFolder: false)]);

		// Act, Assert
		asFolder
			.Should()
			.NotEqual(asFile);
	}

	/// <summary>
	/// <see cref="ClipboardPayloadHasher.HashFiles" />: ordering of the items affects the hash.
	/// </summary>
	[Test]
	public void HashFiles_Is_Order_Sensitive()
	{
		// Arrange
		ClipboardFileSystemEntry a = new(FirstItemPath, IsFolder: false);

		ClipboardFileSystemEntry b = new(SecondItemPath, IsFolder: false);

		// Act, Assert
		ClipboardPayloadHasher.HashFiles([a, b])
			.Should()
			.NotEqual(ClipboardPayloadHasher.HashFiles([b, a]));
	}

	/// <summary>
	/// <see cref="ClipboardPayloadHasher.HashText" />: plain and formatted text hash differently.
	/// </summary>
	[Test]
	public void HashText_Differs_Between_Plain_And_Formatted()
	{
		// Arrange
		byte[] plain = ClipboardPayloadHasher.HashText("t", null, null);

		byte[] withHtml = ClipboardPayloadHasher.HashText("t", "<b>x</b>", null);

		byte[] withRtf = ClipboardPayloadHasher.HashText("t", null, @"{\rtf1 x}");

		// Act, Assert
		plain
			.Should()
			.NotEqual(withHtml);

		plain
			.Should()
			.NotEqual(withRtf);
	}

	/// <summary>
	/// <see cref="ClipboardPayloadHasher.HashText" />: only the presence of companion
	/// formats matters, not their (delayed-rendered) payloads.
	/// </summary>
	[Test]
	public void HashText_Ignores_Companion_Payload_Differences()
	{
		// Act, Assert
		ClipboardPayloadHasher.HashText("t", "<a>one</a>", null)
			.Should()
			.Equal(ClipboardPayloadHasher.HashText("t", "<b>two</b>", null));
	}
	#endregion
}
