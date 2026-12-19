// Pairs with App_Icon.md.

#:package Svg.Skia
#:package System.CommandLine
#:package System.IO.Hashing
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using SkiaSharp;
using Svg.Skia;
using System.Buffers.Binary;
using System.CommandLine;
using System.IO.Hashing;
using System.Security.Cryptography;
using System.Text;

RootCommand command =
[
	with(
		"Makes the icon files of the application from its SVG drawing: the Windows icon and the 256-pixel PNG beside " +
		"the drawing and the icon of the macOS app. Every PNG in them carries the SHA-256 of the SVG in a tEXt chunk, " +
		"which a guard test compares with the current SVG.")
];

command.SetAction(static _ => MakeIcons());

return command.Parse(args).Invoke();

static int MakeIcons()
{
	string assets = Path.Combine(RepositoryPaths.Root, "src", "DataOrganizer.UI", "Assets");

	string source = Path.Combine(assets, "Logo.svg");

	byte[] svg = File.ReadAllBytes(source);

	string text = Encoding.UTF8.GetString(svg);

	// .gitattributes checks the SVG out with CRLF on every system: the hash of other line ends would not match the
	// checkout.
	if (text.ReplaceLineEndings("\r\n") != text)
	{
		Console.Error.WriteLine($"{source} has a line end other than CRLF: save it with CRLF and run again.");

		return 1;
	}

	string hash = Convert.ToHexStringLower(SHA256.HashData(svg));

	using LogoRenderer logo = new(svg, hash);

	// The largest image goes last: GDI+, with which the theme of the bundle draws its logo, takes the last image and
	// fails on a small PNG image in that place. Windows itself takes an image by its size.
	File.WriteAllBytes(Path.Combine(assets, "Logo.ico"), IcoFile.Create([16, 24, 32, 48, 256], logo.Render));

	File.WriteAllBytes(Path.Combine(assets, "Logo.256.png"), logo.Render(256));

	// The PNG blocks of Apple's iconutil: 16 to 512 at twice the size, 128 to 512 at their own. macOS draws the PNG of
	// icp4 and icp5 as noise, so 16 and 32 at their own size come from the larger images.
	File.WriteAllBytes(
		Path.Combine(RepositoryPaths.Root, "src", "DataOrganizer.MacOS", "Logo.icns"),
		IcnsFile.Create(
			[
				new("ic11", 32),
				new("ic12", 64),
				new("ic07", 128),
				new("ic13", 256),
				new("ic08", 256),
				new("ic14", 512),
				new("ic09", 512),
				new("ic10", 1024)
			],
			logo.Render));

	Console.WriteLine($"Logo.ico, Logo.256.png and Logo.icns are made from {source}, SHA-256 {hash}.");

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Block of an Apple icon file.
	/// </summary>
	/// <param name="Type">Type of the block, four ASCII letters.</param>
	/// <param name="Size">Width and height of the square image of the block, in pixels.</param>
	internal sealed record IcnsBlock(string Type, int Size);

	/// <summary>
	/// Writes an Apple icon file of PNG images.
	/// </summary>
	internal static class IcnsFile
	{
		#region Data
		/// <summary>
		/// Size of the header of the file and of each block, the type and the length, in bytes.
		/// </summary>
		private const int HeaderSize = 8;
		#endregion

		#region Methods
		/// <summary>
		/// Makes an icon file of blocks of the types, each a square image of its size drawn by the render function.
		/// </summary>
		public static byte[] Create(IReadOnlyList<IcnsBlock> blocks, Func<int, byte[]> render)
		{
			byte[][] images = [.. blocks.Select(x => render(x.Size))];

			byte[] icns = new byte[HeaderSize + images.Sum(static x => HeaderSize + x.Length)];

			Span<byte> span = icns;

			// The magic number, then the length of the file; every number is big-endian.
			"icns"u8.CopyTo(span);

			BinaryPrimitives.WriteInt32BigEndian(span[4..], icns.Length);

			int offset = HeaderSize;

			for (int i = 0; i < images.Length; i++)
			{
				Encoding.ASCII.GetBytes(blocks[i].Type, span[offset..]);

				BinaryPrimitives.WriteInt32BigEndian(span[(offset + 4)..], HeaderSize + images[i].Length);

				images[i].CopyTo(span[(offset + HeaderSize)..]);

				offset += HeaderSize + images[i].Length;
			}

			return icns;
		}
		#endregion
	}

	/// <summary>
	/// Writes a Windows icon file of PNG images.
	/// </summary>
	internal static class IcoFile
	{
		#region Data
		/// <summary>
		/// Size of an entry of the icon directory, in bytes.
		/// </summary>
		private const int EntrySize = 16;

		/// <summary>
		/// Size of the header of the icon directory, in bytes.
		/// </summary>
		private const int HeaderSize = 6;
		#endregion

		#region Methods
		/// <summary>
		/// Makes an icon file of square images of the sizes, in their order, drawn by the render function.
		/// </summary>
		public static byte[] Create(IReadOnlyList<int> sizes, Func<int, byte[]> render)
		{
			byte[][] images = [.. sizes.Select(render)];

			int offset = HeaderSize + (EntrySize * images.Length);

			byte[] icon = new byte[offset + images.Sum(static x => x.Length)];

			Span<byte> span = icon;

			// Reserved 0, type 1 for an icon, the number of images; every number is little-endian.
			BinaryPrimitives.WriteUInt16LittleEndian(span[2..], 1);

			BinaryPrimitives.WriteUInt16LittleEndian(span[4..], (ushort)images.Length);

			for (int i = 0; i < images.Length; i++)
			{
				Span<byte> entry = span.Slice(HeaderSize + (EntrySize * i), EntrySize);

				// Width and height, where 0 stands for 256; no palette; 1 plane of 32 bits per pixel; length and offset.
				byte side = (byte)(sizes[i] == 256 ? 0 : sizes[i]);

				entry[0] = side;

				entry[1] = side;

				BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], 1);

				BinaryPrimitives.WriteUInt16LittleEndian(entry[6..], 32);

				BinaryPrimitives.WriteInt32LittleEndian(entry[8..], images[i].Length);

				BinaryPrimitives.WriteInt32LittleEndian(entry[12..], offset);

				images[i].CopyTo(span[offset..]);

				offset += images[i].Length;
			}

			return icon;
		}
		#endregion
	}

	/// <summary>
	/// Draws the logo as PNG images that carry the SHA-256 of its SVG.
	/// </summary>
	internal sealed class LogoRenderer : IDisposable
	{
		#region Data
		/// <summary>
		/// Keyword of the tEXt chunk with the SHA-256 of the SVG; the guard test reads the chunk by it.
		/// </summary>
		private const string HashKeyword = "Source SHA-256";

		/// <summary>
		/// SHA-256 of the SVG, in lowercase hexadecimal.
		/// </summary>
		private readonly string _hash;

		/// <summary>
		/// Picture of the SVG; the loader owns it.
		/// </summary>
		private readonly SKPicture _picture;

		/// <summary>
		/// Loader of the SVG.
		/// </summary>
		private readonly SKSvg _svg = new();
		#endregion

		#region Constructors
		/// <summary>
		/// Loads the picture of the SVG.
		/// </summary>
		public LogoRenderer(byte[] svg, string hash)
		{
			using MemoryStream stream = new(svg);

			_picture = _svg.Load(stream) ?? throw new InvalidDataException("The SVG holds no picture.");

			_hash = hash;
		}
		#endregion

		#region Methods
		/// <inheritdoc />
		public void Dispose() => _svg.Dispose();

		/// <summary>
		/// Draws the logo as a square PNG image of the size, in pixels.
		/// </summary>
		public byte[] Render(int size)
		{
			using SKSurface surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));

			surface.Canvas.Clear(SKColors.Transparent);

			surface.Canvas.Scale(size / _picture.CullRect.Width, size / _picture.CullRect.Height);

			surface.Canvas.DrawPicture(_picture);

			using SKImage image = surface.Snapshot();

			using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);

			return PngText.Insert(png.ToArray(), HashKeyword, _hash);
		}
		#endregion
	}

	/// <summary>
	/// Adds text chunks to PNG images.
	/// </summary>
	internal static class PngText
	{
		#region Data
		/// <summary>
		/// Length of the signature and the IHDR chunk, which every PNG image starts with, in bytes.
		/// </summary>
		private const int HeaderLength = 33;
		#endregion

		#region Methods
		/// <summary>
		/// Returns the image with a tEXt chunk of the keyword and the text right after its IHDR chunk.
		/// </summary>
		public static byte[] Insert(byte[] png, string keyword, string text)
		{
			byte[] data = Encoding.Latin1.GetBytes($"{keyword}\0{text}");

			// Length, type, data and the CRC of the type and the data; the numbers are big-endian.
			byte[] chunk = new byte[data.Length + 12];

			BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);

			"tEXt"u8.CopyTo(chunk.AsSpan(4));

			data.CopyTo(chunk, 8);

			BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(data.Length + 8), Crc32.HashToUInt32(chunk.AsSpan(4, data.Length + 4)));

			return [.. png.AsSpan(0, HeaderLength), .. chunk, .. png.AsSpan(HeaderLength)];
		}
		#endregion
	}
}
