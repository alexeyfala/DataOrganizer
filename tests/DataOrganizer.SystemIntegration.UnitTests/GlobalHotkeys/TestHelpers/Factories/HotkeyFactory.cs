using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.TestSupport.Common;
using SharpHook.Data;
using System;
using System.Collections.Generic;

namespace DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.TestHelpers.Factories;

/// <summary>
/// Factory methods that build hotkey objects filled with random values.
/// </summary>
internal static class HotkeyFactory
{
	#region Methods
	/// <summary>
	/// Creates a file with one hotkey of the given key and mask.
	/// </summary>
	public static FileDto CreateFileWithHotkey(KeyCode code, EventMask mask)
	{
		FileDto file = ItemDtoFactory.CreateFileDto();

		file
			.Hotkeys
			.Add(new()
			{
				Code = code,
				Id = Guid.NewGuid(),
				Index = 0,
				Mask = mask
			});

		return file;
	}

	/// <summary>
	/// Creates the required number of random <see cref="HotkeyDto" /> objects.
	/// </summary>
	public static IEnumerable<HotkeyDto> CreateHotkeyDtos(int count)
	{
		for (int i = 0; i < count; i++)
		{
			yield return new()
			{
				Code = RandomValues.CreateEnumValue<KeyCode>(),
				Id = Guid.NewGuid(),
				Index = default,
				Mask = RandomValues.CreateEnumValue<EventMask>()
			};
		}
	}

	/// <summary>
	/// Creates a <see cref="HotkeyDto" /> per key stroke of <paramref name="hotkeys" />, indexed in their order, with one
	/// random id for the whole sequence.
	/// </summary>
	public static IEnumerable<HotkeyDto> CreateHotkeyDtos(KeyStroke[] hotkeys)
	{
		Guid id = Guid.NewGuid();

		for (int i = 0; i < hotkeys.Length; i++)
		{
			KeyStroke hotkey = hotkeys[i];

			yield return new()
			{
				Code = hotkey.Code,
				Id = id,
				Index = i,
				Mask = hotkey.Mask
			};
		}
	}
	#endregion
}
