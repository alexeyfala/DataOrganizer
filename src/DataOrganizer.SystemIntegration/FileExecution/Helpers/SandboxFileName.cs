using DataOrganizer.Infrastructure.FileSystemOperations.Helpers;
using System;
using System.IO;
using System.Text;

namespace DataOrganizer.SystemIntegration.FileExecution.Helpers;

/// <summary>
/// Turns the name of an object into the name of its file in the sandbox, one that every file system accepts.
/// </summary>
internal static class SandboxFileName
{
	#region Data
	/// <summary>
	/// Character put in place of each one a file name cannot hold, and the whole name when nothing is left of it.
	/// </summary>
	private const char Replacement = '_';
	#endregion

	#region Methods
	/// <summary>
	/// Returns the name of the file in the sandbox for an object with the given name.
	/// </summary>
	public static string Create(string name)
	{
		string fileName = FileNameHelper
			.TrimIgnoredTail(ReplaceForbiddenChars(name))
			.ToString();

		if (FileNameRules.IsReserved(fileName))
		{
			fileName = Replacement + fileName;
		}

		fileName = FileNameHelper
			.TrimIgnoredTail(Shorten(fileName))
			.ToString();

		return fileName.Length > 0
			? fileName
			: Replacement.ToString();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the name with every character that a file name cannot hold replaced.
	/// </summary>
	private static string ReplaceForbiddenChars(string name)
	{
		// Stryker disable once Block,Statement : the copy below holds the same characters
		if (!name.AsSpan().ContainsAny(FileNameRules.ForbiddenChars))
		{
			return name;
		}

		return string.Create(name.Length, name, static (destination, source) =>
		{
			source.CopyTo(destination);

			foreach (ref char character in destination)
			{
				if (FileNameRules.ForbiddenChars.Contains(character))
				{
					character = Replacement;
				}
			}
		});
	}

	/// <summary>
	/// Returns the name cut down to the longest file name, with its extension and its characters kept whole.
	/// </summary>
	private static string Shorten(string fileName)
	{
		// Stryker disable once Block,Statement : the cut below keeps a name that fits whole
		if (Encoding.UTF8.GetByteCount(fileName) <= FileNameRules.MaxByteCount)
		{
			return fileName;
		}

		string extension = Path.GetExtension(fileName);

		int budget = FileNameRules.MaxByteCount - Encoding.UTF8.GetByteCount(extension);

		// An extension that leaves no room for the rest of the name is cut along with it.
		if (budget <= 0)
		{
			extension = string.Empty;

			budget = FileNameRules.MaxByteCount;
		}

		ReadOnlySpan<char> stem = fileName.AsSpan(0, fileName.Length - extension.Length);

		int length = 0;

		foreach (Rune rune in stem.EnumerateRunes())
		{
			budget -= rune.Utf8SequenceLength;

			if (budget < 0)
			{
				break;
			}

			length += rune.Utf16SequenceLength;
		}

		return string.Concat(stem[..length], extension);
	}
	#endregion
}
