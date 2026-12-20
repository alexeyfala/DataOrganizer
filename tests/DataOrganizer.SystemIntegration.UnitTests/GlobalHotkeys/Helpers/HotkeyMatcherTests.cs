using AwesomeAssertions;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Helpers;
using DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.TestHelpers.Factories;
using SharpHook.Data;

namespace DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.Helpers;

/// <summary>
/// Tests of <see cref="HotkeyMatcher" /> type.
/// </summary>
[TestFixture]
internal sealed class HotkeyMatcherTests
{
	#region Methods
	/// <summary>
	/// <see cref="HotkeyMatcher.FindFile" />: the file whose hotkey the typed keys end with is found, in a folder too.
	/// </summary>
	[Test]
	public void FindFile_Finds_The_File_Whose_Hotkey_Ends_The_Typed_Keys()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		FileDto file = ItemDtoFactory.CreateFileDto();

		file
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(
			[
				new()
				{
					Code = KeyCode.VcA,
					Mask = EventMask.LeftCtrl
				},
				new()
				{
					Code = KeyCode.VcB,
					Mask = EventMask.LeftCtrl
				}
			]));

		folder
			.Children
			.Add(file);

		KeyStroke[] typed =
		[
			new()
			{
				Code = KeyCode.VcX,
				Mask = EventMask.LeftCtrl
			},
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			},
			new()
			{
				Code = KeyCode.VcB,
				Mask = EventMask.LeftCtrl
			}
		];

		// Act
		FileDto? result = HotkeyMatcher.FindFile([folder], typed);

		// Assert
		result
			.Should()
			.BeSameAs(file);
	}

	/// <summary>
	/// <see cref="HotkeyMatcher.FindFile" />: a stored hotkey matches whatever lock keys were on when it was recorded.
	/// </summary>
	[Test]
	public void FindFile_Ignores_The_Lock_Keys_Of_A_Stored_Hotkey()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		file
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(
			[
				new()
				{
					Code = KeyCode.VcA,
					Mask = EventMask.LeftCtrl | EventMask.CapsLock
				}
			]));

		KeyStroke[] typed =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		// Act
		FileDto? result = HotkeyMatcher.FindFile([file], typed);

		// Assert
		result
			.Should()
			.BeSameAs(file);
	}

	/// <summary>
	/// <see cref="HotkeyMatcher.FindFile" />: a file without hotkeys matches no typed keys.
	/// </summary>
	[Test]
	public void FindFile_Passes_Over_A_File_Without_Hotkeys()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		KeyStroke[] typed =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		// Act
		FileDto? result = HotkeyMatcher.FindFile([file], typed);

		// Assert
		result
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="HotkeyMatcher.FindFile" />: keys that end no hotkey find no file.
	/// </summary>
	[Test]
	public void FindFile_Without_A_Matching_Hotkey_Is_Null()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		file
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(
			[
				new()
				{
					Code = KeyCode.VcA,
					Mask = EventMask.LeftCtrl
				}
			]));

		KeyStroke[] typed =
		[
			new()
			{
				Code = KeyCode.VcB,
				Mask = EventMask.LeftCtrl
			}
		];

		// Act
		FileDto? result = HotkeyMatcher.FindFile([file], typed);

		// Assert
		result
			.Should()
			.BeNull();
	}
	#endregion
}
