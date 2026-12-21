using Bogus;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Constants;
using DataOrganizer.SystemIntegration.FileExecution.Helpers;
using DataOrganizer.Workflows.SampleSeeding.Dto;
using SharpHook.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace DataOrganizer.Workflows.SampleSeeding.Helpers;

/// <summary>
/// Objects of the virtual file system made up for trying the application: files of known types sorted into folders and a
/// branch of nested folders with files of unknown types.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Sample data for debugging, kept without tests")]
internal sealed class SampleHierarchy
{
	#region Data
	/// <summary>
	/// Password of the encrypted folders.
	/// </summary>
	public const string KeeperPassword = "123456789";

	/// <summary>
	/// Format of the time of a run in the name of its folder.
	/// </summary>
	public const string RunFolderDateFormat = "dd.MM.yyyy HH:mm:ss";

	/// <summary>
	/// Length of the binary contents of a file, in bytes.
	/// </summary>
	private const int BinaryLength = 512;

	/// <summary>
	/// Number of records in a dataset of one type of records.
	/// </summary>
	private const int DatasetRecordCount = 20;

	/// <summary>
	/// Name of a file with emoji, two of them made of several characters.
	/// </summary>
	private const string EmojiName = "Party \U0001F389 family \U0001F468‍\U0001F469‍\U0001F467 flag \U0001F1E9\U0001F1EA.txt";

	/// <summary>
	/// Characters of a made-up extension.
	/// </summary>
	private const string ExtensionAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

	/// <summary>
	/// Length of a made-up extension.
	/// </summary>
	private const int ExtensionLength = 3;

	/// <summary>
	/// Name of a file with every character that Windows refuses in a file name.
	/// </summary>
	private const string ForbiddenName = "Forbidden \" * / : < > ? \\ |.txt";

	/// <summary>
	/// Number of records of each type on each level of the dataset of groups.
	/// </summary>
	private const int GroupedRecordCount = 2;

	/// <summary>
	/// Number of records of each type in the large dataset.
	/// </summary>
	private const int LargeRecordCount = 350;

	/// <summary>
	/// Number of times the words of a file name too long for a file system repeat.
	/// </summary>
	private const int LongNameRepeats = 12;

	/// <summary>
	/// Share of the objects of the random branch with a made-up note.
	/// </summary>
	private const float NoteShare = 0.25f;

	/// <summary>
	/// Number of datasets in each folder of the random branch.
	/// </summary>
	private const int RandomDatasetCount = 1;

	/// <summary>
	/// Number of folder levels under the folder of the random branch.
	/// </summary>
	private const int RandomDepth = 3;

	/// <summary>
	/// Number of files in each folder of the random branch.
	/// </summary>
	private const int RandomFileCount = 2;

	/// <summary>
	/// Number of subfolders in each folder of the random branch above its last level.
	/// </summary>
	private const int RandomFolderCount = 2;

	/// <summary>
	/// Name of the folder of the random branch.
	/// </summary>
	private const string RandomFolderName = "Random";

	/// <summary>
	/// Number of nested levels of groups in the records of a dataset.
	/// </summary>
	private const int RecordLevels = 3;

	/// <summary>
	/// Number of sets of records in a dataset of the random branch.
	/// </summary>
	private const int RecordRepeats = 20;

	/// <summary>
	/// Start of the name of the folder of a run.
	/// </summary>
	private const string RunFolderPrefix = "Samples";

	/// <summary>
	/// Modifier held down for every key of the hotkey of a snippet.
	/// </summary>
	private const EventMask SnippetMask = EventMask.LeftCtrl;

	/// <summary>
	/// Cyrillic code page of the Windows console, which .NET provides apart from its built-in encodings.
	/// </summary>
	private static readonly Encoding Cp866 = CodePagesEncodingProvider
		.Instance
		.GetEncoding("cp866")!;

	/// <summary>
	/// First keys of the hotkeys of the snippets, tried from left to right along the rows of the keyboard, the top row first.
	/// </summary>
	private static readonly KeyCode[] HotkeyLeaders =
	[
		KeyCode.VcQ, KeyCode.VcW, KeyCode.VcE, KeyCode.VcR, KeyCode.VcT, KeyCode.VcY, KeyCode.VcU, KeyCode.VcI, KeyCode.VcO, KeyCode.VcP,
		KeyCode.VcA, KeyCode.VcS, KeyCode.VcD, KeyCode.VcF, KeyCode.VcG, KeyCode.VcH, KeyCode.VcJ, KeyCode.VcK, KeyCode.VcL,
		KeyCode.VcZ, KeyCode.VcX, KeyCode.VcC, KeyCode.VcV, KeyCode.VcB, KeyCode.VcN, KeyCode.VcM
	];

	/// <summary>
	/// Name of a file longer than a file system allows.
	/// </summary>
	private static readonly string LongName = $"{string.Join(", ", Enumerable.Repeat("a name that goes on and on", LongNameRepeats))}.txt";

	/// <summary>
	/// Order of the names in a folder: regardless of case, with numbers compared by their value.
	/// </summary>
	private static readonly StringComparer NameComparer = StringComparer.Create(
		CultureInfo.InvariantCulture,
		CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

	/// <summary>
	/// UTF-16 in little-endian order that writes no byte order mark.
	/// </summary>
	private static readonly Encoding UnmarkedUtf16 = new UnicodeEncoding(bigEndian: false, byteOrderMark: false);

	/// <summary>
	/// Cyrillic code page of Windows, which .NET provides apart from its built-in encodings.
	/// </summary>
	private static readonly Encoding Windows1251 = CodePagesEncodingProvider
		.Instance
		.GetEncoding("windows-1251")!;

	/// <summary>
	/// Identifiers of the files made so far whose contents are to be damaged once they are encrypted.
	/// </summary>
	private readonly List<Guid> _damagedFileIds = [];

	/// <summary>
	/// Contents of every dataset of the random branch.
	/// </summary>
	private readonly byte[] _datasetContents;

	/// <summary>
	/// Source of the made-up values of the texts and extensions.
	/// </summary>
	private readonly Faker _faker = SampleFaker.Create();

	/// <summary>
	/// Objects made so far, each after its folder.
	/// </summary>
	private readonly List<ExplorerItemBase> _items = [];

	/// <summary>
	/// Identifiers of the folders made so far that are to be encrypted.
	/// </summary>
	private readonly List<Guid> _keeperIds = [];

	/// <summary>
	/// Time of the run in UTC, when every object is created and updated.
	/// </summary>
	private readonly DateTime _now;

	/// <summary>
	/// Contents of every file of the random branch.
	/// </summary>
	private readonly byte[] _plainContents;

	/// <summary>
	/// Source of the records of the datasets.
	/// </summary>
	private readonly SampleRecords _records = new();

	/// <inheritdoc cref="ISyntaxRegistry" />
	private readonly ISyntaxRegistry _syntaxRegistry;

	/// <summary>
	/// Hotkeys a snippet must not clash with: those of the saved files and those given out so far.
	/// </summary>
	private readonly List<KeyStroke[]> _takenHotkeys;

	/// <summary>
	/// Number of made-up notes given out so far.
	/// </summary>
	private int _noteCount;
	#endregion

	#region Constructors
	/// <summary>
	/// Makes the contents shared by the files and by the datasets of the random branch.
	/// </summary>
	private SampleHierarchy(
		DateTime now,
		KeyStroke[][] takenHotkeys,
		ISyntaxRegistry syntaxRegistry)
	{
		_now = now;

		_syntaxRegistry = syntaxRegistry;

		_takenHotkeys = [.. takenHotkeys];

		_plainContents = TextDefaults
			.Encoding
			.GetBytes(SampleDocuments.CreateText(_faker));

		// Each set makes records of its own, with values of their own.
		IEnumerable<DatasetRecordBase> records = Enumerable
			.Range(0, RecordRepeats)
			.SelectMany(_ => _records.CreateRandomRecords(levels: RecordLevels));

		_datasetContents = TextDefaults
			.Encoding
			.GetBytes(SerializeRecords(records));
	}
	#endregion

	#region Methods
	/// <summary>
	/// Creates the objects of a run under a folder of its own at a position of the root; each object comes after its folder,
	/// and the hotkeys of the snippets keep clear of the given ones. The folder is named after <paramref name="localNow" />,
	/// the local time of <paramref name="now" />.
	/// </summary>
	public static SampleObjects Create(
		int rootIndex,
		DateTime now,
		DateTime localNow,
		KeyStroke[][] takenHotkeys,
		ISyntaxRegistry syntaxRegistry)
	{
		return new SampleHierarchy(now, takenHotkeys, syntaxRegistry).Build(rootIndex, localNow);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// <c>True</c> when one hotkey is a run of keys inside the other, so that typing the longer one fires both.
	/// </summary>
	private static bool Clashes(KeyStroke[] first, KeyStroke[] second)
	{
		return first.Length >= second.Length
			? first.AsSpan().IndexOf(second) >= 0
			: second.AsSpan().IndexOf(first) >= 0;
	}

	/// <summary>
	/// Returns a hotkey whose keys are all pressed with the modifier of the snippets.
	/// </summary>
	private static KeyStroke[] CreateHotkey(params ReadOnlySpan<KeyCode> keys)
	{
		KeyStroke[] hotkey = new KeyStroke[keys.Length];

		for (int i = 0; i < keys.Length; i++)
		{
			hotkey[i] = new KeyStroke
			{
				Code = keys[i],
				Mask = SnippetMask
			};
		}

		return hotkey;
	}

	/// <summary>
	/// Returns the stored keys of the hotkey of a file, in the order they are pressed.
	/// </summary>
	private static Collection<HotkeyEntity> CreateHotkeyEntities(KeyStroke[] hotkey, Guid ownerId) => [.. hotkey.Select((x, index) => new HotkeyEntity
	{
		Code = x.Code,
		Id = Guid.NewGuid(),
		Index = index,
		Mask = x.Mask,
		OwnerId = ownerId
	})];

	/// <summary>
	/// Returns the first half of a text, so that a structured text breaks off unfinished.
	/// </summary>
	private static string CutInHalf(string text) => text[..(text.Length / 2)];

	/// <summary>
	/// Returns a text in an encoding, after the byte order mark of the encoding when it has one.
	/// </summary>
	private static byte[] Encode(string text, Encoding encoding) => [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];

	/// <summary>
	/// Returns a note of an object that is not encrypted in its stored binary form.
	/// </summary>
	private static byte[]? EncodeNote(string? note) => note is null ? null : TextDefaults.Encoding.GetBytes(note);

	/// <summary>
	/// Returns the text of a dataset that holds records.
	/// </summary>
	private static string SerializeRecords(IEnumerable<DatasetRecordBase> records) => JsonSerializer.Serialize(records, JsonDefaults.Options);

	/// <summary>
	/// Adds a file or a dataset to a folder.
	/// </summary>
	private FileEntity AddFile(
		FolderEntity parent,
		string name,
		EntityKind kind,
		byte[] contents,
		string? note = null,
		bool isFavorite = false,
		KeyStroke[]? hotkey = null)
	{
		Guid id = Guid.NewGuid();

		FileEntity file = new()
		{
			Contents = contents,
			CreatedAt = _now,
			Hotkeys = hotkey is null ? [] : CreateHotkeyEntities(hotkey, id),
			Id = id,
			IsFavorite = isFavorite,
			Kind = kind,
			Name = name,
			Note = EncodeNote(note),
			ParentId = parent.Id,
			UpdatedAt = _now
		};

		_items.Add(file);

		return file;
	}

	/// <summary>
	/// Adds a folder to another one, or to the root when there is no parent.
	/// </summary>
	private FolderEntity AddFolder(
		FolderEntity? parent,
		string name,
		string? note = null)
	{
		FolderEntity folder = new()
		{
			CreatedAt = _now,
			Id = Guid.NewGuid(),
			Kind = EntityKind.Folder,
			Name = name,
			Note = EncodeNote(note),
			ParentId = parent?.Id,
			UpdatedAt = _now
		};

		_items.Add(folder);

		return folder;
	}

	/// <summary>
	/// Adds the files of known types and the datasets, each into the folder of its row; a row names the folder by its path,
	/// and the folders of the path are made on first use.
	/// </summary>
	private void AddKnownFiles(FolderEntity root)
	{
		// The place of an object in its folder comes from its name.
		SampleFile[] files =
		[
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "Program.cs",
				Text = SampleText.CSharp
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "Module.fs",
				Text = SampleText.FSharp
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "Module.vb",
				Text = SampleText.VisualBasic
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "main.c",
				Text = SampleText.C
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "main.cpp",
				Text = SampleText.CPlusPlus
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "Main.java",
				Text = SampleText.Java
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "main.go",
				Text = SampleText.Go
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "main.rs",
				Text = SampleText.Rust
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "Main.swift",
				Text = SampleText.Swift
			},
			new()
			{
				Folder = "Code",
				Kind = EntityKind.File,
				Name = "main.dart",
				Text = SampleText.Dart
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.py",
				Text = SampleText.Python
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.js",
				Text = SampleText.JavaScript
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.ps1",
				Text = SampleText.PowerShell
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.sh",
				Text = SampleText.Shell
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.bat",
				Text = SampleText.Batch
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.rb",
				Text = SampleText.Ruby
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.lua",
				Text = SampleText.Lua
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.pl",
				Text = SampleText.Perl
			},
			new()
			{
				Folder = "Scripts",
				Kind = EntityKind.File,
				Name = "script.php",
				Text = SampleText.Php
			},
			new()
			{
				Folder = "Web",
				Kind = EntityKind.File,
				Name = "index.html",
				Text = SampleDocuments.CreateHtml(_faker)
			},
			new()
			{
				Folder = "Web",
				Kind = EntityKind.File,
				Name = "styles.css",
				Text = SampleDocuments.CreateCss(_faker)
			},
			new()
			{
				Folder = "Web",
				Kind = EntityKind.File,
				Name = "styles.scss",
				Text = SampleDocuments.CreateScss(_faker)
			},
			new()
			{
				Folder = "Web",
				Kind = EntityKind.File,
				Name = "app.ts",
				Text = SampleText.TypeScript
			},
			new()
			{
				Folder = "Web",
				Kind = EntityKind.File,
				Name = "App.tsx",
				Text = SampleText.TypeScriptReact
			},
			new()
			{
				Folder = "Web",
				Kind = EntityKind.File,
				Name = "Index.cshtml",
				Text = SampleText.Razor
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "appsettings.json",
				Text = SampleDocuments.CreateJson(_faker)
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "settings.jsonc",
				Text = SampleDocuments.CreateJsonWithComments(_faker)
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "catalog.xml",
				Text = SampleDocuments.CreateXml(_faker)
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "transform.xsl",
				Text = SampleText.Xsl
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "config.yaml",
				Text = SampleDocuments.CreateYaml(_faker)
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "settings.ini",
				Text = SampleDocuments.CreateIni(_faker)
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "query.sql",
				Text = SampleDocuments.CreateSql(_faker)
			},
			new()
			{
				Folder = "Data",
				Kind = EntityKind.File,
				Name = "users.csv",
				Text = SampleDocuments.CreateCsv(_faker)
			},
			new()
			{
				Folder = "Documents",
				Kind = EntityKind.File,
				Name = "README.md",
				Text = SampleDocuments.CreateMarkdown(_faker)
			},
			new()
			{
				Folder = "Documents",
				Kind = EntityKind.File,
				Name = "notes.txt",
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Documents",
				Kind = EntityKind.File,
				Name = "app.log",
				Text = SampleDocuments.CreateLog(_faker)
			},
			new()
			{
				Folder = "Documents",
				Kind = EntityKind.File,
				Name = "article.tex",
				Text = SampleDocuments.CreateLatex(_faker)
			},
			new()
			{
				Folder = "Documents",
				Kind = EntityKind.File,
				Name = "changes.diff",
				Text = SampleDocuments.CreateDiff(_faker)
			},
			new()
			{
				Folder = "Project",
				Kind = EntityKind.File,
				Name = "App.csproj",
				Text = SampleText.MsBuild
			},
			new()
			{
				Folder = "Project",
				Kind = EntityKind.File,
				Name = "MainWindow.axaml",
				Text = SampleText.Xaml
			},
			new()
			{
				Folder = "Project",
				Kind = EntityKind.File,
				Name = "build.dockerfile",
				Text = SampleText.Dockerfile
			},
			new()
			{
				Folder = "Project",
				Kind = EntityKind.File,
				Name = "build.mk",
				Text = SampleText.Makefile
			},
			new()
			{
				Folder = "Project",
				Kind = EntityKind.File,
				Name = ".gitignore",
				Text = SampleText.GitIgnore
			},
			new()
			{
				Folder = "Project",
				Kind = EntityKind.File,
				Name = ".editorconfig",
				Text = SampleText.EditorConfig
			},
			new()
			{
				Folder = "Datasets",
				Kind = EntityKind.Dataset,
				Name = "Values",
				Text = SerializeRecords(_records.CreateValueRecords(DatasetRecordCount))
			},
			new()
			{
				Folder = "Datasets",
				Kind = EntityKind.Dataset,
				Name = "Key values",
				Text = SerializeRecords(_records.CreateKeyValueRecords(DatasetRecordCount))
			},
			new()
			{
				Folder = "Datasets",
				Kind = EntityKind.Dataset,
				Name = "Groups",
				Text = SerializeRecords(_records.CreateRandomRecords(GroupedRecordCount, RecordLevels))
			},
			new()
			{
				Folder = "Datasets",
				Kind = EntityKind.Dataset,
				Name = "Large",
				Text = SerializeRecords(_records.CreateRandomRecords(LargeRecordCount))
			},
			new()
			{
				Folder = "Encrypted/Passwords",
				Kind = EntityKind.File,
				Name = "recovery-codes.txt",
				Text = SampleDocuments.CreateRecoveryCodes(_faker)
			},
			new()
			{
				Folder = "Encrypted/Passwords",
				Kind = EntityKind.File,
				Name = "secrets.json",
				Text = SampleDocuments.CreateSecrets(_faker)
			},
			new()
			{
				Folder = "Encrypted/Passwords",
				Kind = EntityKind.Dataset,
				Name = "Accounts",
				Text = SerializeRecords(_records.CreateAccounts(DatasetRecordCount))
			},
			new()
			{
				Folder = "Encrypted/Private/Documents",
				Kind = EntityKind.File,
				Name = "diary.md",
				Text = SampleDocuments.CreateMarkdown(_faker)
			},
			new()
			{
				Folder = "Encrypted/Private/Documents",
				Kind = EntityKind.File,
				Name = "contacts.csv",
				Text = SampleDocuments.CreateCsv(_faker)
			},
			new()
			{
				Folder = "Encrypted/Private/Scripts",
				Kind = EntityKind.File,
				Name = "backup.bat",
				Text = SampleText.Batch
			},
			new()
			{
				Folder = "Encrypted/Private",
				Kind = EntityKind.Dataset,
				Name = "Records",
				Text = SerializeRecords(_records.CreateRandomRecords(GroupedRecordCount, RecordLevels))
			},
			new()
			{
				Folder = "Encrypted/Private",
				Kind = EntityKind.Dataset,
				Name = "Large",
				Text = SerializeRecords(_records.CreateRandomRecords(LargeRecordCount))
			},
			new()
			{
				Folder = "Snippets",
				Kind = EntityKind.File,
				Name = "address.txt",
				Text = SampleSnippets.CreateAddress(_faker)
			},
			new()
			{
				Folder = "Snippets",
				Kind = EntityKind.File,
				Name = "bank.txt",
				Text = SampleSnippets.CreateBankDetails(_faker)
			},
			new()
			{
				Folder = "Snippets",
				Kind = EntityKind.File,
				Name = "email.txt",
				Text = SampleSnippets.CreateEmail(_faker)
			},
			new()
			{
				Folder = "Snippets",
				Kind = EntityKind.File,
				Name = "phone.txt",
				Text = SampleSnippets.CreatePhoneNumber(_faker)
			},
			new()
			{
				Folder = "Snippets",
				Kind = EntityKind.File,
				Name = "signature.txt",
				Text = SampleSnippets.CreateSignature(_faker)
			},
			new()
			{
				Folder = "Snippets/Secret",
				Kind = EntityKind.File,
				Name = "card.txt",
				Text = SampleSnippets.CreateCardPin(_faker)
			},
			new()
			{
				Folder = "Snippets/Secret",
				Kind = EntityKind.File,
				Name = "door.txt",
				Text = SampleSnippets.CreateDoorCode(_faker)
			},
			new()
			{
				Folder = "Snippets/Secret",
				Kind = EntityKind.File,
				Name = "router.txt",
				Text = SampleSnippets.CreateRouterPassword(_faker)
			},
			new()
			{
				Folder = "Snippets/Secret",
				Kind = EntityKind.File,
				Name = "wifi.txt",
				Text = SampleSnippets.CreateWifi(_faker)
			},
			new()
			{
				Folder = "Edge cases/Broken",
				Kind = EntityKind.Dataset,
				Name = "Records",
				Text = CutInHalf(SerializeRecords(_records.CreateValueRecords(DatasetRecordCount)))
			},
			new()
			{
				Folder = "Edge cases/Broken/Protected",
				Kind = EntityKind.File,
				Name = "letter.txt",
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = LongName,
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = "CON.txt",
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = "copy.txt",
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = "copy.txt",
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = ForbiddenName,
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = "notes.txt.",
				Text = SampleDocuments.CreateText(_faker)
			},
			new()
			{
				Folder = "Edge cases/Names",
				Kind = EntityKind.File,
				Name = EmojiName,
				Text = SampleDocuments.CreateText(_faker)
			}
		];

		// The snippets are favorites with a hotkey: a first key, then two keys along a column of the keyboard, down it for
		// the plain snippets and up it for the encrypted ones.
		Dictionary<string, KeyCode[]> snippets = new()
		{
			["Snippets/address.txt"] = [KeyCode.VcA, KeyCode.VcZ],
			["Snippets/bank.txt"] = [KeyCode.VcS, KeyCode.VcX],
			["Snippets/email.txt"] = [KeyCode.VcD, KeyCode.VcC],
			["Snippets/phone.txt"] = [KeyCode.VcF, KeyCode.VcV],
			["Snippets/signature.txt"] = [KeyCode.VcG, KeyCode.VcB],
			["Snippets/Secret/card.txt"] = [KeyCode.VcZ, KeyCode.VcA],
			["Snippets/Secret/door.txt"] = [KeyCode.VcX, KeyCode.VcS],
			["Snippets/Secret/router.txt"] = [KeyCode.VcC, KeyCode.VcD],
			["Snippets/Secret/wifi.txt"] = [KeyCode.VcV, KeyCode.VcF]
		};

		Dictionary<string, KeyStroke[]?> hotkeys = snippets.ToDictionary(static x => x.Key, x => TakeHotkey(x.Value));

		// Only a few objects have a note, found by their path.
		Dictionary<string, string> notes = new()
		{
			["Edge cases/Broken"] = SampleNotes.CreateEncryptedFolder(KeeperPassword),
			["Edge cases/Broken/Protected/letter.txt"] = SampleNotes.DamagedContents,
			["Edge cases/Broken/Records"] = SampleNotes.TruncatedRecords,
			["Edge cases/Broken/report.txt"] = SampleNotes.BinaryContents,
			["Edge cases/Encodings/cp866.bat"] = SampleNotes.Cp866Script,
			["Edge cases/Encodings/utf-16-no-bom.txt"] = SampleNotes.Utf16NoBomText,
			["Edge cases/Encodings/utf-16.txt"] = SampleNotes.Utf16Text,
			["Edge cases/Encodings/utf-8-bom.txt"] = SampleNotes.Utf8BomText,
			["Edge cases/Encodings/windows-1251.txt"] = SampleNotes.Windows1251Text,
			[$"Edge cases/Names/{LongName}"] = SampleNotes.LongName,
			["Edge cases/Names/CON.txt"] = SampleNotes.DeviceName,
			["Edge cases/Names/copy.txt"] = SampleNotes.DuplicateName,
			[$"Edge cases/Names/{ForbiddenName}"] = SampleNotes.ForbiddenCharacters,
			["Edge cases/Names/notes.txt."] = SampleNotes.TrailingDot,
			[$"Edge cases/Names/{EmojiName}"] = SampleNotes.EmojiName,
			["Encrypted"] = SampleNotes.CreateEncryptedFolder(KeeperPassword),
			["Encrypted/Passwords"] = SampleNotes.Keeper,
			["Encrypted/Passwords/recovery-codes.txt"] = SampleNotes.RecoveryCodes,
			["Encrypted/Private"] = SampleNotes.Keeper,
			["Encrypted/Private/Scripts/backup.bat"] = SampleNotes.EncryptedScript,
			["Scripts"] = SampleNotes.Scripts,
			["Snippets"] = SampleNotes.CreateSnippetsFolder(
				hotkeys.Select(static x => KeyValuePair.Create(x.Key["Snippets/".Length..], x.Value)),
				KeeperPassword),
			["Snippets/Secret"] = SampleNotes.Keeper
		};

		// The folders that are encrypted once the objects are saved.
		HashSet<string> keepers = ["Edge cases/Broken/Protected", "Encrypted/Passwords", "Encrypted/Private", "Snippets/Secret"];

		// The files whose ciphertext is damaged once their folder is encrypted.
		HashSet<string> damaged = ["Edge cases/Broken/Protected/letter.txt"];

		Dictionary<string, FolderEntity> folders = [];

		foreach (SampleFile file in files)
		{
			AddFileAt(
				file.Folder,
				file.Name,
				file.Kind,
				TextDefaults.Encoding.GetBytes(file.Text));
		}

		// These contents are written byte for byte rather than as UTF-8 text.
		string russianText = SampleDocuments.CreateRussianText(_faker);

		AddFileAt(
			"Edge cases/Broken",
			"report.txt",
			EntityKind.File,
			_faker.Random.Bytes(BinaryLength));

		// A script of the console, which takes its lines with Windows line breaks.
		AddFileAt(
			"Edge cases/Encodings",
			"cp866.bat",
			EntityKind.File,
			Encode($"@echo off\r\necho {russianText}\r\npause\r\n", Cp866));

		// Latin letters give the text the zero bytes by which it is found to be UTF-16 without a mark.
		AddFileAt(
			"Edge cases/Encodings",
			"utf-16-no-bom.txt",
			EntityKind.File,
			Encode($"Hello, world! {russianText}", UnmarkedUtf16));

		AddFileAt(
			"Edge cases/Encodings",
			"utf-16.txt",
			EntityKind.File,
			Encode(russianText, Encoding.Unicode));

		AddFileAt(
			"Edge cases/Encodings",
			"utf-8-bom.txt",
			EntityKind.File,
			Encode(russianText, Encoding.UTF8));

		AddFileAt(
			"Edge cases/Encodings",
			"windows-1251.txt",
			EntityKind.File,
			Encode(russianText, Windows1251));

		// Adds an object to the folder of a path, with the note, the hotkey and the damage listed for its path.
		void AddFileAt(
			string folderPath,
			string name,
			EntityKind kind,
			byte[] contents)
		{
			string path = $"{folderPath}/{name}";

			FileEntity file = AddFile(
				GetOrAddFolder(folderPath),
				name,
				kind,
				contents,
				notes.GetValueOrDefault(path),
				snippets.ContainsKey(path),
				hotkeys.GetValueOrDefault(path));

			if (!damaged.Contains(path))
			{
				return;
			}

			_damagedFileIds.Add(file.Id);
		}

		// Returns the folder of a path, made on first use after the folders above it.
		FolderEntity GetOrAddFolder(string path)
		{
			if (folders.TryGetValue(path, out FolderEntity? folder))
			{
				return folder;
			}

			int separator = path.LastIndexOf('/', StringComparison.Ordinal);

			folder = AddFolder(
				separator < 0 ? root : GetOrAddFolder(path[..separator]),
				path[(separator + 1)..],
				notes.GetValueOrDefault(path));

			folders.Add(path, folder);

			if (keepers.Contains(path))
			{
				_keeperIds.Add(folder.Id);
			}

			return folder;
		}
	}

	/// <summary>
	/// Fills a folder of the random branch with subfolders above the last level, files and datasets.
	/// </summary>
	private void AddRandomContents(
		FolderEntity folder,
		string path,
		int level)
	{
		if (level < RandomDepth)
		{
			for (int number = 1; number <= RandomFolderCount; number++)
			{
				// The name holds the path of the folder in the branch, such as 1.2.1.
				string childPath = path.Length == 0 ? $"{number}" : $"{path}.{number}";

				FolderEntity subfolder = AddFolder(
					folder,
					$"Folder {childPath}",
					CreateRandomNote());

				AddRandomContents(
					subfolder,
					childPath,
					level + 1);
			}
		}

		for (int number = 1; number <= RandomFileCount; number++)
		{
			AddFile(
				folder,
				CreateRandomFileName(number),
				EntityKind.File,
				_plainContents,
				CreateRandomNote());
		}

		for (int number = 1; number <= RandomDatasetCount; number++)
		{
			AddFile(
				folder,
				$"Dataset {number}",
				EntityKind.Dataset,
				_datasetContents,
				CreateRandomNote());
		}
	}

	/// <summary>
	/// Makes the objects of the run, the folder of the run first.
	/// </summary>
	private SampleObjects Build(int rootIndex, DateTime localNow)
	{
		FolderEntity root = AddFolder(
			parent: null,
			name: $"{RunFolderPrefix} {localNow.ToString(RunFolderDateFormat, CultureInfo.InvariantCulture)}",
			note: SampleNotes.RunFolder);

		root.Index = rootIndex;

		AddKnownFiles(root);

		FolderEntity randomFolder = AddFolder(
			root,
			RandomFolderName,
			SampleNotes.RandomFolder);

		AddRandomContents(
			randomFolder,
			path: string.Empty,
			level: 0);

		SortChildren();

		return new()
		{
			DamagedFileIds = [.. _damagedFileIds],
			Items = [.. _items],
			KeeperIds = [.. _keeperIds]
		};
	}

	/// <summary>
	/// Returns the name of a file of the random branch, with an extension that neither a grammar nor the check of
	/// executables knows.
	/// </summary>
	private string CreateRandomFileName(int number)
	{
		while (true)
		{
			string extension = _faker
				.Random
				.String2(ExtensionLength, ExtensionAlphabet);

			string name = $"File {number}.{extension}";

			if (_syntaxRegistry.FindLanguage(name) is null && !ExecutableFileDetector.IsExecutable(name))
			{
				return name;
			}
		}
	}

	/// <summary>
	/// Returns a made-up note for a share of the objects of the random branch, or <c>null</c> for the others.
	/// </summary>
	private string? CreateRandomNote() => _faker.Random.Bool(NoteShare)
		? SampleNotes.Create(_faker, _noteCount++)
		: null;

	/// <summary>
	/// Numbers the children of every folder: subfolders first, then files and datasets, each group by name.
	/// </summary>
	private void SortChildren()
	{
		// The folder of the run keeps the position it was given among the objects of the root.
		IEnumerable<IGrouping<Guid?, ExplorerItemBase>> families = _items
			.Where(x => x.ParentId is not null)
			.GroupBy(x => x.ParentId);

		foreach (IGrouping<Guid?, ExplorerItemBase> children in families)
		{
			foreach ((int index, ExplorerItemBase child) in children
				.OrderBy(x => x.Kind != EntityKind.Folder)
				.ThenBy(x => x.Name, NameComparer)
				.Index())
			{
				child.Index = index;
			}
		}
	}

	/// <summary>
	/// Gives out the hotkey of a snippet: the first key that leaves it clear of the hotkeys in use, then the keys of the
	/// snippet; <c>null</c> when every first key is taken.
	/// </summary>
	private KeyStroke[]? TakeHotkey(KeyCode[] keys)
	{
		foreach (KeyCode leader in HotkeyLeaders)
		{
			KeyStroke[] hotkey = CreateHotkey([leader, .. keys]);

			if (_takenHotkeys.Any(x => Clashes(x, hotkey)))
			{
				continue;
			}

			_takenHotkeys.Add(hotkey);

			return hotkey;
		}

		return null;
	}
	#endregion
}
