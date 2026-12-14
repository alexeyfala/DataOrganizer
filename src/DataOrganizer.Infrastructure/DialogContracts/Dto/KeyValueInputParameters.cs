using DataOrganizer.Infrastructure.DialogContracts.Constants;
using System;

namespace DataOrganizer.Infrastructure.DialogContracts.Dto;

/// <summary>
/// What a dialog that asks for a key and a value offers.
/// </summary>
public sealed class KeyValueInputParameters
{
	#region Properties
	/// <summary>
	/// Text for the default button.
	/// </summary>
	public required string DefaultButtonText { get; init; }

	/// <summary>
	/// Identifier of the dialog host that shows the dialog; the one of the main window by default.
	/// </summary>
	public string DialogHostIdentifier { get; init; } = DialogHostIdentifiers.Main;

	/// <summary>
	/// Text shown above the input fields.
	/// </summary>
	public required string Header { get; init; }

	/// <summary>
	/// <c>True</c> when the edited text is sensitive: a copy of it carries the clipboard sensitivity markers.
	/// </summary>
	public bool IsSensitive { get; init; }

	/// <summary>
	/// Key.
	/// </summary>
	public string? Key { get; init; }

	/// <summary>
	/// Hint for the <see cref="Key" /> input field.
	/// </summary>
	public string? KeyHint { get; init; }

	/// <summary>
	/// Check of the text of the <see cref="Key" /> input field: the text of its error, or <c>null</c> when the text is
	/// accepted; with no check every text but white space is.
	/// </summary>
	public Func<string, string?>? KeyValidator { get; init; }

	/// <summary>
	/// <c>True</c> when the <see cref="Key" /> input field is masked with a reveal button.
	/// </summary>
	public bool MaskKeyInput { get; init; }

	/// <summary>
	/// <c>True</c> when the <see cref="Value" /> input field is masked with a reveal button.
	/// </summary>
	public bool MaskValueInput { get; init; }

	/// <summary>
	/// Text of a second way to confirm, offered in the list of the default button; <c>null</c> for none.
	/// </summary>
	public string? SecondaryConfirmText { get; init; }

	/// <summary>
	/// Value.
	/// </summary>
	public string? Value { get; init; }

	/// <summary>
	/// Hint for the <see cref="Value" /> input field.
	/// </summary>
	public string? ValueHint { get; init; }
	#endregion
}
