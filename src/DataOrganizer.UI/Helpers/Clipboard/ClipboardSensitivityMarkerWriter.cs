using Avalonia.Input;
using DataOrganizer.Shared.Constants;
using DataOrganizer.SystemIntegration.Clipboard.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.Helpers.Clipboard;

/// <summary>
/// Builds and attaches the platform-specific clipboard sensitivity markers so clipboard history.
/// </summary>
internal static class ClipboardSensitivityMarkerWriter
{
	#region Data
	/// <summary>
	/// Values of the sensitivity markers by their formats, written alongside a sensitive payload; platform-specific, empty
	/// on unsupported platforms.
	/// </summary>
	private static readonly KeyValuePair<DataFormat<byte[]>, byte[]>[] MarkersToWrite = BuildMarkersToWrite();

	/// <summary>
	/// Application-scoped ownership marker format identifying a sensitive payload this application placed.
	/// </summary>
	private static readonly DataFormat<byte[]> OwnershipFormat = DataFormat.CreateBytesApplicationFormat(ClipboardSensitivityMarkers.AutoClearOwnership);
	#endregion

	#region Methods
	/// <summary>
	/// Attaches the sensitivity markers to <paramref name="item" />.
	/// </summary>
	public static void AttachSensitivityMarkers(DataTransferItem item)
	{
		foreach ((DataFormat<byte[]> format, byte[] value) in MarkersToWrite)
		{
			item.Set(format, value);
		}

		item.Set(OwnershipFormat, [1]);
	}

	/// <summary>
	/// <c>True</c> when <paramref name="formats" /> carries the ownership marker, i.e. the current clipboard content is a sensitive payload this application placed.
	/// </summary>
	public static bool ContainsOwnershipMarker(IReadOnlyList<DataFormat> formats)
	{
		return formats.Any(static format => format.Identifier == OwnershipFormat.Identifier);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds the platform-specific sensitivity markers.
	/// </summary>
	private static KeyValuePair<DataFormat<byte[]>, byte[]>[] BuildMarkersToWrite()
	{
		// Presence is enough for most markers; the Cloud Clipboard ones expect a DWORD 0.
		byte[] presenceMarker = [0];

		byte[] dwordZero = [0, 0, 0, 0];

		if (OperatingSystem.IsWindows())
		{
			return
			[
				new(DataFormat.CreateBytesPlatformFormat(ClipboardSensitivityMarkers.ExcludeFromMonitorProcessing), presenceMarker),
				new(DataFormat.CreateBytesPlatformFormat(ClipboardSensitivityMarkers.CanIncludeInClipboardHistory), dwordZero),
				new(DataFormat.CreateBytesPlatformFormat(ClipboardSensitivityMarkers.CanUploadToCloudClipboard), dwordZero),
				new(DataFormat.CreateBytesPlatformFormat(ClipboardSensitivityMarkers.ClipboardViewerIgnore), presenceMarker)
			];
		}

		if (OperatingSystem.IsLinux())
		{
			return [new(DataFormat.CreateBytesPlatformFormat(ClipboardSensitivityMarkers.KdePasswordManagerHint), TextDefaults.Encoding.GetBytes("secret"))];
		}

		if (OperatingSystem.IsMacOS())
		{
			return [new(DataFormat.CreateBytesPlatformFormat(ClipboardSensitivityMarkers.NsPasteboardConcealedType), presenceMarker)];
		}

		return [];
	}
	#endregion
}
