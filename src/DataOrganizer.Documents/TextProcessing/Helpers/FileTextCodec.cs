using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Shared.Extensions;
using System;
using System.Buffers;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Unicode;

namespace DataOrganizer.Documents.TextProcessing.Helpers;

/// <summary>
/// Reading of the text of a file from its bytes and writing it back in the encoding of the bytes.
/// </summary>
public static class FileTextCodec
{
	#region Properties
	/// <summary>
	/// Encodings that a text can be read in, as a list offers them: Unicode first, then the others by description.
	/// </summary>
	public static IReadOnlyList<SelectorChoice> EncodingChoices { get; } = CreateEncodingChoices();
	#endregion

	#region Data
	/// <summary>
	/// Code page of UTF-8, which cannot read the bytes that need a fallback.
	/// </summary>
	private const int Utf8CodePage = 65001;

	/// <summary>
	/// Code page of Windows for Western European languages, the fallback where no other is known.
	/// </summary>
	private const int WesternCodePage = 1252;

	/// <summary>
	/// Control characters that a text does not hold: all of them but the tab, the line breaks, the form feed, the end of
	/// file mark of DOS and the escape of terminal colors.
	/// </summary>
	private static readonly SearchValues<byte> BinaryControls = SearchValues.Create(
	[
		0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08,
		0x0E, 0x0F, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19,
		0x1C, 0x1D, 0x1E, 0x1F
	]);

	/// <summary>
	/// Encodings of <see cref="EncodingChoices" />, by web name.
	/// </summary>
	private static readonly FrozenDictionary<string, Encoding> Encodings = GetEncodingInfos()
		.Select(static x => x.GetEncoding())
		.ToFrozenDictionary(
			static x => x.WebName,
			StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Encoding of the bytes that have no byte order mark and are not UTF-8: the code page of programs without Unicode.
	/// </summary>
	private static readonly Encoding Fallback = FindFallback();

	/// <summary>
	/// Encodings that a byte order mark tells; the mark of UTF-32 LE starts with that of UTF-16 LE, so it comes first.
	/// </summary>
	private static readonly Encoding[] MarkedEncodings =
	[
		Encoding.UTF8,
		Encoding.UTF32,
		new UTF32Encoding(bigEndian: true, byteOrderMark: true),
		Encoding.Unicode,
		Encoding.BigEndianUnicode
	];

	/// <summary>
	/// Byte values that each encoding of <see cref="EncodingChoices" /> cannot read alone or would not write back the
	/// same, by web name.
	/// </summary>
	private static readonly Lazy<FrozenDictionary<string, SearchValues<byte>>> UnreadableLoneBytes =
		new(CreateUnreadableLoneBytes);
	#endregion

	#region Methods
	/// <summary>
	/// Returns an encoding of <see cref="EncodingChoices" /> by its web name, with the byte order mark the bytes of a file
	/// start with; <c>null</c> for a name the list does not hold.
	/// </summary>
	internal static FileEncoding? Choose(ReadOnlySpan<byte> contents, string name)
	{
		if (!Encodings.TryGetValue(name, out Encoding? encoding))
		{
			return null;
		}

		// The mark comes from the bytes, so the list offers each Unicode encoding once.
		return new FileEncoding
		{
			Encoding = encoding,
			HasByteOrderMark = !encoding.Preamble.IsEmpty && contents.StartsWith(encoding.Preamble)
		};
	}

	/// <summary>
	/// Returns the byte values that each encoding of <see cref="EncodingChoices" /> cannot read alone or would not write
	/// back the same, by web name.
	/// </summary>
	internal static FrozenDictionary<string, SearchValues<byte>> CreateUnreadableLoneBytes()
	{
		return Encodings.ToFrozenDictionary(
			static x => x.Key,
			static x => SearchValues.Create(FindUnreadableLoneBytes(x.Value)),
			StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Returns the encoding of the bytes of a file, with <see cref="Fallback" /> for the ones that are neither marked nor
	/// UTF-8; <c>null</c> when they are not text.
	/// </summary>
	internal static FileEncoding? Detect(ReadOnlySpan<byte> contents) => Detect(contents, Fallback);

	/// <summary>
	/// Returns the encoding of the bytes of a file, with a fallback for the ones that are neither marked nor UTF-8;
	/// <c>null</c> when they are not text.
	/// </summary>
	internal static FileEncoding? Detect(ReadOnlySpan<byte> contents, Encoding fallback)
	{
		foreach (Encoding encoding in MarkedEncodings)
		{
			if (contents.StartsWith(encoding.Preamble))
			{
				return new FileEncoding
				{
					Encoding = encoding,
					HasByteOrderMark = true
				};
			}
		}

		// A zero byte is valid in most encodings, yet in bytes without a mark it means binary data or UTF-16 text.
		if (contents.Contains((byte)0))
		{
			if (FindUnmarkedUtf16(contents) is not { } utf16)
			{
				return null;
			}

			return new FileEncoding
			{
				Encoding = utf16,
				HasByteOrderMark = false
			};
		}

		if (Utf8.IsValid(contents))
		{
			return new FileEncoding
			{
				Encoding = Encoding.UTF8,
				HasByteOrderMark = false
			};
		}

		// A code page reads any bytes, so only control characters tell binary data from its text.
		if (contents.ContainsAny(BinaryControls))
		{
			return null;
		}

		return new FileEncoding
		{
			Encoding = fallback,
			HasByteOrderMark = false
		};
	}

	/// <summary>
	/// Returns the web names of the encodings of <see cref="EncodingChoices" /> that cannot read the bytes of a file or
	/// would not write them back the same.
	/// </summary>
	internal static IReadOnlySet<string> FindUnreadableEncodings(ReadOnlySpan<byte> contents)
	{
		byte[] values = GetByteValues(contents);

		try
		{
			HashSet<string> unreadable = [];

			foreach ((string name, Encoding encoding) in Encodings)
			{
				// The encodings of the list keep no state between characters, so a byte that reads alone begins no longer
				// sequence, and bytes of such values read one by one.
				if (!values.AsSpan().ContainsAny(UnreadableLoneBytes.Value[name]))
				{
					continue;
				}

				// A single-byte encoding reads every byte alone, while another one may read the rest within a longer
				// sequence.
				if (encoding.IsSingleByte || ReadIn(contents, Choose(contents, name)) is null)
				{
					unreadable.Add(name);
				}
			}

			return unreadable;
		}
		// Stryker disable once Block,Statement : the wiped copy is not reachable from outside
		finally
		{
			values.ZeroMemory();
		}
	}

	/// <summary>
	/// Returns the text of the bytes of a file without the byte order mark; <c>null</c> when the encoding cannot read them
	/// or would not write them back the same.
	/// </summary>
	internal static string? TryDecode(ReadOnlySpan<byte> contents, FileEncoding encoding)
	{
		Encoding strict = CreateStrict(encoding.Encoding);

		ReadOnlySpan<byte> preamble = encoding.HasByteOrderMark ? strict.Preamble : [];

		if (!contents.StartsWith(preamble))
		{
			return null;
		}

		ReadOnlySpan<byte> body = contents[preamble.Length..];

		string text;

		byte[] written;

		try
		{
			text = strict.GetString(body);

			written = strict.GetBytes(text);
		}
		catch (Exception ex) when (ex is DecoderFallbackException or EncoderFallbackException)
		{
			return null;
		}

		// Some code pages read several byte sequences as one character, so a save would change the bytes.
		try
		{
			return written.AsSpan().SequenceEqual(body) ? text : null;
		}
		// Stryker disable once Block,Statement : the wiped copy is not reachable from outside
		finally
		{
			written.ZeroMemory();
		}
	}

	/// <summary>
	/// Returns the bytes of a text in the encoding of a file, with its byte order mark; <c>null</c> when a character of the
	/// text is not in the encoding, and then <paramref name="missingCharacter" /> holds it.
	/// </summary>
	internal static byte[]? TryEncode(
		string text,
		FileEncoding encoding,
		out string? missingCharacter)
	{
		Encoding strict = CreateStrict(encoding.Encoding);

		ReadOnlySpan<byte> preamble = encoding.HasByteOrderMark ? strict.Preamble : [];

		try
		{
			byte[] contents = new byte[preamble.Length + strict.GetByteCount(text)];

			preamble.CopyTo(contents);

			strict.GetBytes(text, contents.AsSpan(preamble.Length));

			missingCharacter = null;

			return contents;
		}
		catch (EncoderFallbackException ex)
		{
			// A character outside the basic plane comes as the two halves of its surrogate pair.
			missingCharacter = ex.IsUnknownSurrogate()
				? new string([ex.CharUnknownHigh, ex.CharUnknownLow])
				: ex.CharUnknown.ToString();

			return null;
		}
	}

	/// <summary>
	/// Returns the text of the bytes of a file in the encoding chosen by its web name, or in the one found from the bytes
	/// when there is no choice or it cannot read them; <c>null</c> when they are not text.
	/// </summary>
	internal static FileText? TryRead(ReadOnlySpan<byte> contents, string? chosenEncoding)
	{
		FileEncoding? chosen = chosenEncoding is null ? null : Choose(contents, chosenEncoding);

		return ReadIn(contents, chosen) ?? ReadIn(contents, Detect(contents));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the choice of an encoding, named as the status bar names it and found by its code page and web name.
	/// </summary>
	private static SelectorChoice CreateEncodingChoice(EncodingInfo info)
	{
		Encoding encoding = info.GetEncoding();

		FileEncoding unmarked = new()
		{
			Encoding = encoding,
			HasByteOrderMark = false
		};

		return new()
		{
			Description = info.DisplayName,
			Id = encoding.WebName,
			Name = unmarked.Name,
			SearchTerms = [info.CodePage.ToString(CultureInfo.InvariantCulture), encoding.WebName]
		};
	}

	/// <summary>
	/// Returns the choices of the encodings that a text can be read in: Unicode first, then the others by description.
	/// </summary>
	private static SelectorChoice[] CreateEncodingChoices()
	{
		EncodingInfo[] infos = GetEncodingInfos();

		// Only the Unicode encodings have a byte order mark; UTF-8 leads them, and the others follow by code page.
		IEnumerable<EncodingInfo> unicode = infos
			.Where(static x => !x.GetEncoding().Preamble.IsEmpty)
			.OrderBy(static x => x.CodePage == Utf8CodePage ? 0 : x.CodePage);

		IEnumerable<EncodingInfo> others = infos
			.Where(static x => x.GetEncoding().Preamble.IsEmpty)
			.OrderBy(static x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
			.ThenBy(static x => x.Name, StringComparer.OrdinalIgnoreCase);

		return [.. unicode
			.Concat(others)
			.Select(CreateEncodingChoice)];
	}

	/// <summary>
	/// Returns a copy of an encoding that throws on bytes it cannot read and on characters it cannot write, rather than
	/// putting replacements or look-alikes in their place.
	/// </summary>
	private static Encoding CreateStrict(Encoding encoding)
	{
		Encoding strict = (Encoding)encoding.Clone();

		strict.DecoderFallback = DecoderFallback.ExceptionFallback;

		strict.EncoderFallback = EncoderFallback.ExceptionFallback;

		return strict;
	}

	/// <summary>
	/// Returns the code page of programs without Unicode: the one of the system on Windows and the one of the region on
	/// macOS and Linux.
	/// </summary>
	private static Encoding FindFallback()
	{
		EncodingProvider provider = CodePagesEncodingProvider.Instance;

		// The system may run such programs in UTF-8, which cannot read the bytes that need a fallback.
		if (OperatingSystem.IsWindows() && provider.GetEncoding(0) is { CodePage: not Utf8CodePage } system)
		{
			return system;
		}

		// The application changes only the language of its interface, so the culture keeps the region of the system.
		int regionCodePage = CultureInfo
			.CurrentCulture
			.TextInfo
			.ANSICodePage;

		// Stryker disable once all : runs on macOS and Linux only, while the mutation run is on Windows
		return (regionCodePage > 0 ? provider.GetEncoding(regionCodePage) : null)
			?? provider.GetEncoding(WesternCodePage)!;
	}

	/// <summary>
	/// Returns UTF-16 in the byte order that puts every zero byte in the high byte of its code unit, as Latin letters
	/// have it; <c>null</c> when neither order does or a code unit is a control character that no text holds.
	/// </summary>
	private static Encoding? FindUnmarkedUtf16(ReadOnlySpan<byte> contents)
	{
		if (contents.Length % 2 != 0)
		{
			return null;
		}

		// Little-endian order puts the high byte of a code unit second, big-endian order first.
		if (FitsUtf16(contents, highByte: 1))
		{
			return Encoding.Unicode;
		}

		return FitsUtf16(contents, highByte: 0) ? Encoding.BigEndianUnicode : null;
	}

	/// <summary>
	/// Returns the byte values that an encoding cannot read alone or would not write back the same.
	/// </summary>
	private static byte[] FindUnreadableLoneBytes(Encoding encoding)
	{
		// Marks instead of the exceptions of a strict copy, thousands of which would freeze the list under a debugger: a
		// byte that is not read or not written back comes back as two bytes or more.
		Encoding marking = (Encoding)encoding.Clone();

		// Stryker disable once String : an empty mark comes back as no byte, which tells the byte apart as well
		marking.DecoderFallback = new DecoderReplacementFallback("\uFFFF");

		// Stryker disable once String : an empty mark comes back as no byte, which tells the byte apart as well
		marking.EncoderFallback = new EncoderReplacementFallback("??");

		return [.. Enumerable
			.Range(0, byte.MaxValue + 1)
			.Select(static x => (byte)x)
			.Where(x => marking.GetBytes(marking.GetString([x])) is not [var written] || written != x)];
	}

	/// <summary>
	/// <c>True</c> when, with the high byte of each code unit at an offset, no low byte is zero and no code unit is a
	/// control character that no text holds.
	/// </summary>
	private static bool FitsUtf16(ReadOnlySpan<byte> contents, int highByte)
	{
		for (int i = 0; i < contents.Length; i += 2)
		{
			byte low = contents[i + 1 - highByte];

			if (low == 0 || (contents[i + highByte] == 0 && BinaryControls.Contains(low)))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Returns each value that occurs among the bytes of a file once, in ascending order.
	/// </summary>
	private static byte[] GetByteValues(ReadOnlySpan<byte> contents)
	{
		bool[] occurs = new bool[byte.MaxValue + 1];

		foreach (byte value in contents)
		{
			occurs[value] = true;
		}

		return [.. Enumerable
			.Range(0, occurs.Length)
			.Where(x => occurs[x])
			.Select(static x => (byte)x)];
	}

	/// <summary>
	/// Returns the encodings of .NET and the code pages of Windows that come with it.
	/// </summary>
	private static EncodingInfo[] GetEncodingInfos()
	{
		return [.. Encoding
			.GetEncodings()
			.Concat(CodePagesEncodingProvider.Instance.GetEncodings())
			.DistinctBy(static x => x.CodePage)];
	}

	/// <summary>
	/// Returns the text of the bytes of a file in an encoding; <c>null</c> without an encoding or when it cannot read them.
	/// </summary>
	private static FileText? ReadIn(ReadOnlySpan<byte> contents, FileEncoding? encoding)
	{
		if (encoding is null || TryDecode(contents, encoding) is not { } text)
		{
			return null;
		}

		return new()
		{
			Encoding = encoding,
			Text = text
		};
	}
	#endregion
}
