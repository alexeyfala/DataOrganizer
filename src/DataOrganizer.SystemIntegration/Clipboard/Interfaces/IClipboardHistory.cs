using DataOrganizer.SystemIntegration.Clipboard.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DataOrganizer.SystemIntegration.Clipboard.Interfaces;

/// <summary>
/// The entries of the clipboard history, newest first, and the rules that keep them; used on the UI thread only.
/// </summary>
internal interface IClipboardHistory
{
	#region Properties
	/// <summary>
	/// History entries, newest first; pinned entries sit atop.
	/// </summary>
	ObservableCollection<ClipboardLogEntryBase> Entries { get; }

	/// <summary>
	/// Hash of the payload the clipboard held at the last poll; <c>null</c> when it held nothing to capture, no poll saw it
	/// yet or it was forgotten.
	/// </summary>
	byte[]? LastPayloadHash { get; }
	#endregion

	#region Methods
	/// <summary>
	/// Removes the entries, keeping the pinned ones when asked; returns how many entries are left.
	/// </summary>
	int Clear(bool preservePinned);

	/// <summary>
	/// Forgets the last observed payload, so the next poll captures the clipboard's content as new.
	/// </summary>
	void ForgetLastPayload();

	/// <summary>
	/// Drops the active highlight and the last observed payload once the clipboard holds nothing to capture.
	/// </summary>
	void HandleClipboardCleared();

	/// <summary>
	/// Records a payload seen on the clipboard by its hash, creating its entry only when it is new; only a payload marked as
	/// restored answers a restore.
	/// </summary>
	void HandleNewPayload(
		byte[] hash,
		Func<ClipboardLogEntryBase> entryFactory,
		bool isSensitive,
		bool isRestored);

	/// <summary>
	/// Makes a restored entry the active one, atop unless its position is kept, and waits for the clipboard to hand it back.
	/// </summary>
	void MarkRestored(ClipboardLogEntryBase entry, bool keepPosition);

	/// <summary>
	/// Merges <paramref name="entries" /> below the current ones, skipping hash duplicates and enforcing the history cap.
	/// Raises no change notification.
	/// </summary>
	void Merge(IReadOnlyList<ClipboardLogEntryBase> entries);

	/// <summary>
	/// Removes an entry, a pinned one too; <c>false</c> when it is not in the history.
	/// </summary>
	bool Remove(ClipboardLogEntryBase entry);

	/// <summary>
	/// Toggles the pinned state of an entry and repositions it: pinned entries are kept atop the history and survive
	/// clearing and trimming.
	/// </summary>
	void TogglePin(ClipboardLogEntryBase entry);
	#endregion
}
