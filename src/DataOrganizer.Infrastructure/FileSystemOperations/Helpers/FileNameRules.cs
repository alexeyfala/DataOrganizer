using DataOrganizer.Infrastructure.FileSystemOperations.Enums;
using System;
using System.Buffers;
using System.Collections.Frozen;
using System.IO;
using System.Linq;
using System.Text;

namespace DataOrganizer.Infrastructure.FileSystemOperations.Helpers;

/// <summary>
/// The rules a file name keeps to be accepted by Windows, Linux and macOS alike; the rules of Windows, which cover the
/// others, come from <see href="https://learn.microsoft.com/windows/win32/fileio/naming-a-file" />.
/// </summary>
public static class FileNameRules
{
	#region Properties
	/// <summary>
	/// Characters Windows refuses in a file name, the directory separators of every system among them; Linux and macOS
	/// refuse only some of them.
	/// </summary>
	public static SearchValues<char> ForbiddenChars { get; } = SearchValues.Create(
	[
		.. Enumerable
			.Range(0, ' ')
			.Select(x => (char)x),
		.. PrintableForbiddenChars
	]);
	#endregion

	#region Data
	/// <summary>
	/// Longest file name in UTF-8 bytes: the limit of Linux and macOS, which also keeps within the limit of Windows.
	/// </summary>
	public const int MaxByteCount = 255;

	/// <summary>
	/// Longest full path that every program of Windows opens: <c>MAX_PATH</c> without its terminating null.
	/// </summary>
	public const int MaxPathLength = 259;

	/// <summary>
	/// Characters of <see cref="ForbiddenChars" /> other than the control ones, in the order Windows names them.
	/// </summary>
	public const string PrintableForbiddenChars = "\\/:*?\"<>|";

	/// <summary>
	/// Names of the devices that Windows takes a file name for, even with an extension.
	/// </summary>
	private static readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>> ReservedNames = new[]
	{
		"AUX",
		"CON",
		"NUL",
		"PRN",
		"COM0",
		"COM1",
		"COM2",
		"COM3",
		"COM4",
		"COM5",
		"COM6",
		"COM7",
		"COM8",
		"COM9",
		"COM¹",
		"COM²",
		"COM³",
		"LPT0",
		"LPT1",
		"LPT2",
		"LPT3",
		"LPT4",
		"LPT5",
		"LPT6",
		"LPT7",
		"LPT8",
		"LPT9",
		"LPT¹",
		"LPT²",
		"LPT³"
	}.ToFrozenSet(StringComparer.OrdinalIgnoreCase).GetAlternateLookup<ReadOnlySpan<char>>();
	#endregion

	#region Methods
	/// <summary>
	/// Returns the first rule that <paramref name="fileName" /> breaks as the name of a file in
	/// <paramref name="directoryPath" />.
	/// </summary>
	public static FileNameViolation FindViolation(string fileName, string directoryPath)
	{
		if (fileName.Length == 0)
		{
			return FileNameViolation.Empty;
		}

		if (fileName.AsSpan().ContainsAny(ForbiddenChars))
		{
			return FileNameViolation.ForbiddenChar;
		}

		if (IsReserved(fileName))
		{
			return FileNameViolation.ReservedName;
		}

		if (FileNameHelper.TrimIgnoredTail(fileName).Length < fileName.Length)
		{
			return FileNameViolation.IgnoredTail;
		}

		if (Encoding.UTF8.GetByteCount(fileName) > MaxByteCount)
		{
			return FileNameViolation.TooLong;
		}

		return Path.Combine(directoryPath, fileName).Length > MaxPathLength
			? FileNameViolation.PathTooLong
			: FileNameViolation.None;
	}

	/// <summary>
	/// <c>True</c> when Windows takes the file name for a device.
	/// </summary>
	public static bool IsReserved(string fileName)
	{
		ReadOnlySpan<char> stem = fileName.AsSpan();

		int dotIndex = stem.IndexOf('.');

		if (dotIndex >= 0)
		{
			stem = stem[..dotIndex];
		}

		return ReservedNames.Contains(FileNameHelper.TrimIgnoredTail(stem));
	}
	#endregion
}
