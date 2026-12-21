using DataOrganizer.SystemIntegration.Clipboard.Models;
using System;

namespace DataOrganizer.SystemIntegration.Clipboard.Dto;

/// <summary>
/// Payload of the clipboard as the history keeps it.
/// </summary>
/// <param name="Hash">Hash of the payload, by which the history tells copies apart.</param>
/// <param name="CreateEntry">Factory of the entry of the payload.</param>
internal sealed record ClipboardPayload(byte[] Hash, Func<ClipboardLogEntryBase> CreateEntry);
