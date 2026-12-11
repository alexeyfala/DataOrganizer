using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Models;
using System.Collections.Generic;

namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Result of unlocking the persisted clipboard log.
/// </summary>
/// <param name="Status">The unlock outcome.</param>
/// <param name="Entries">Entries loaded from disk, newest first; empty unless <see cref="Status" /> is
/// <see cref="ClipboardLogStatus.Unlocked" />.</param>
public sealed record ClipboardLogUnlockResult(
	ClipboardLogStatus Status,
	IReadOnlyList<ClipboardLogEntryBase> Entries);
