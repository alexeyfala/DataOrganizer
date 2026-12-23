using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Enums;
using DataOrganizer.Infrastructure.FileSystemOperations.Helpers;
using DataOrganizer.Shared.Properties;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DataOrganizer.Documents.Notepad.Services;

/// <inheritdoc cref="INotepadFileNames" />
internal sealed class NotepadFileNames : INotepadFileFilter, INotepadFileNames
{
	#region Data
	/// <summary>
	/// Extension of the files of the texts, as the notepad writes it.
	/// </summary>
	private const string TextFileExtension = ".txt";

	/// <summary>
	/// Directory the files of the texts live in.
	/// </summary>
	private readonly string _directoryPath;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the folder of the notepad from the environment of the instance.
	/// </summary>
	public NotepadFileNames(IAppEnvironment appEnvironment) => _directoryPath = appEnvironment.NotepadDirectoryPath;
	#endregion

	#region Methods
	/// <inheritdoc />
	public string? FindNameError(string name, IEnumerable<string> otherNames)
	{
		if (name.Trim().Length < name.Length)
		{
			return Strings.NameCannotStartOrEndWithSpace;
		}

		return FileNameRules.FindViolation(GetFileName(name), _directoryPath) switch
		{
			FileNameViolation.None => otherNames.Contains(name, StringComparer.OrdinalIgnoreCase)
				? Strings.NameIsTaken
				: null,
			FileNameViolation.ForbiddenChar => string.Format(
				CultureInfo.CurrentCulture,
				Strings.NameCannotContainCharactersFormat,
				string.Join(' ', FileNameRules.PrintableForbiddenChars.AsEnumerable())),
			FileNameViolation.ReservedName => Strings.NameIsReservedByWindows,

			// A name with the extension is never empty and never ends in a dot or a space, so only the length is left.
			_ => Strings.NameIsTooLong
		};
	}

	/// <inheritdoc />
	public string GetFileName(string name) => name + TextFileExtension;

	/// <inheritdoc />
	public string[] GetNames(IReadOnlyList<string> fileNames)
	{
		string[] names = [.. fileNames.Select(x => Path
			.GetFileNameWithoutExtension(x)
			.Trim())];

		bool[] isKept = [.. names.Select((x, i) => x.Length > 0 && GetFileName(x) == fileNames[i])];

		// A file already named after its tab keeps the name, so no file the user left alone is renamed.
		HashSet<string> takenNames = new(names.Where((_, i) => isKept[i]), StringComparer.OrdinalIgnoreCase);

		for (int i = 0; i < names.Length; i++)
		{
			if (isKept[i])
			{
				continue;
			}

			names[i] = names[i].Length == 0
				? GetNewName(takenNames)
				: GetFreeName(names[i], takenNames);

			takenNames.Add(names[i]);
		}

		return names;
	}

	/// <inheritdoc />
	public string GetNewName(IEnumerable<string> takenNames)
	{
		HashSet<string> names = new(takenNames, StringComparer.OrdinalIgnoreCase);

		// One of the numbers up to one past the count of the names is always free.
		return Enumerable
			.Range(1, names.Count + 1)
			.Select(x => $"{Strings.New} {x}")
			.First(x => !names.Contains(x));
	}

	/// <inheritdoc />
	public bool IsNotepadFile(string fileName)
	{
		return Path
			.GetExtension(fileName)
			.Equals(TextFileExtension, StringComparison.OrdinalIgnoreCase);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns <paramref name="name" /> when no name of <paramref name="takenNames" /> has it, otherwise the name with the
	/// smallest number from 2 in brackets that none has.
	/// </summary>
	private static string GetFreeName(string name, HashSet<string> takenNames)
	{
		string freeName = name;

		for (int number = 2; takenNames.Contains(freeName); number++)
		{
			freeName = $"{name} ({number})";
		}

		return freeName;
	}
	#endregion
}
