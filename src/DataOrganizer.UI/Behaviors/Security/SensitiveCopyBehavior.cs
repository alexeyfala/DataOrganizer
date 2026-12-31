using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.Extensions.Views;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Behaviors.Security;

/// <summary>
/// Writes the copy taken from the attached <see cref="TextBox" /> or <see cref="SelectableTextBlock" /> where the built-in
/// one falls short: a sensitive text gets the clipboard sensitivity markers, and a link in a text block its address.
/// </summary>
internal sealed class SensitiveCopyBehavior : Behavior<Control>
{
	#region Properties
	/// <summary>
	/// <c>True</c> while the text of the attached control is sensitive.
	/// </summary>
	public bool IsSensitive
	{
		get => GetValue(IsSensitiveProperty);
		set => SetValue(IsSensitiveProperty, value);
	}

	/// <inheritdoc cref="IClipboardTextWriter" />
	public IClipboardTextWriter? Writer
	{
		get => GetValue(WriterProperty);
		set => SetValue(WriterProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="IsSensitive" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsSensitiveProperty = AvaloniaProperty
		.Register<SensitiveCopyBehavior, bool>(name: nameof(IsSensitive));

	/// <summary>
	/// Identifies the <see cref="Writer" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IClipboardTextWriter?> WriterProperty = AvaloniaProperty
		.Register<SensitiveCopyBehavior, IClipboardTextWriter?>(name: nameof(Writer));
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="TextBox.CopyingToClipboardEvent" /> and
	/// <see cref="SelectableTextBlock.CopyingToClipboardEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_CopyingToClipboard(object? sender, RoutedEventArgs e)
	{
		if (!IsSensitive && !HasLinks(sender))
		{
			return;
		}

		TakeOver(GetSelectedText(sender), cutFrom: null, e);
	}

	/// <summary>
	/// <see cref="TextBox.CuttingToClipboardEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_CuttingToClipboard(object? sender, RoutedEventArgs e)
	{
		if (!IsSensitive || sender is not TextBox textBox)
		{
			return;
		}

		TakeOver(textBox.SelectedText, textBox, e);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		switch (AssociatedObject)
		{
			case TextBox textBox:
				textBox.AddHandler(TextBox.CopyingToClipboardEvent, AssociatedObject_CopyingToClipboard);

				textBox.AddHandler(TextBox.CuttingToClipboardEvent, AssociatedObject_CuttingToClipboard);
				break;

			case SelectableTextBlock textBlock:
				textBlock.AddHandler(SelectableTextBlock.CopyingToClipboardEvent, AssociatedObject_CopyingToClipboard);
				break;
		}
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		switch (AssociatedObject)
		{
			case TextBox textBox:
				textBox.RemoveHandler(TextBox.CopyingToClipboardEvent, AssociatedObject_CopyingToClipboard);

				textBox.RemoveHandler(TextBox.CuttingToClipboardEvent, AssociatedObject_CuttingToClipboard);
				break;

			case SelectableTextBlock textBlock:
				textBlock.RemoveHandler(SelectableTextBlock.CopyingToClipboardEvent, AssociatedObject_CopyingToClipboard);
				break;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Selection of the control the event came from, its links as their addresses.
	/// </summary>
	private static string? GetSelectedText(object? sender)
	{
		return sender switch
		{
			TextBox textBox => textBox.SelectedText,
			SelectableTextBlock { Inlines: { Count: > 0 } inlines } textBlock => inlines.GetText(
				Math.Min(textBlock.SelectionStart, textBlock.SelectionEnd),
				Math.Max(textBlock.SelectionStart, textBlock.SelectionEnd)),
			SelectableTextBlock textBlock => textBlock.SelectedText,
			_ => null
		};
	}

	/// <summary>
	/// Whether the control is a text block with links, which its own copy replaces by a sign.
	/// </summary>
	private static bool HasLinks(object? sender)
	{
		return sender is SelectableTextBlock { Inlines: { } inlines } && inlines
			.OfType<InlineUIContainer>()
			.Any();
	}

	/// <summary>
	/// Writes <paramref name="text" />, with the markers when it is sensitive, then removes it from
	/// <paramref name="cutFrom" /> once the clipboard took it, as the built-in cut does.
	/// </summary>
	private static async Task WriteAsync(
		IClipboardTextWriter writer,
		string text,
		bool isSensitive,
		TextBox? cutFrom)
	{
		bool isWritten = await writer
			.WriteTextAsync(text, isSensitive)
			.ConfigureAwait(true);

		if (!isWritten || cutFrom is null)
		{
			return;
		}

		// Handling the event cancels the built-in cut, the removal of the selection included.
		cutFrom.SelectedText = string.Empty;
	}

	/// <summary>
	/// Takes the copy or the cut of <paramref name="text" /> over from the built-in one.
	/// </summary>
	private void TakeOver(
		string? text,
		TextBox? cutFrom,
		RoutedEventArgs e)
	{
		if (Writer is not { } writer || string.IsNullOrEmpty(text))
		{
			return;
		}

		// Handling the event cancels the built-in write.
		e.Handled = true;

		// The write turns a refusal of the clipboard into false, so nothing is lost with the task.
		_ = WriteAsync(writer, text, IsSensitive, cutFrom);
	}
	#endregion
}
