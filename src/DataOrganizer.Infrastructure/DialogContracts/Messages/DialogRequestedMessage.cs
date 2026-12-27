using DataOrganizer.Infrastructure.DialogContracts.Constants;

namespace DataOrganizer.Infrastructure.DialogContracts.Messages;

/// <summary>
/// Notification raised before a dialog shows in the host <see cref="DialogHostIdentifiers.Main" />, so that the window can
/// open the part of it that holds the host.
/// </summary>
public sealed record DialogRequestedMessage;
