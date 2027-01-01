using Avalonia;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.Views;
using System;

namespace DataOrganizer.UI.Behaviors.Text;

/// <summary>
/// Replies to <see cref="SelectedTextMessage" /> with the text selected in the associated <see cref="DocumentEditorView" />,
/// in its active half, or <see cref="TextEditorBase" /> while it is shown.
/// </summary>
internal sealed class SelectedTextReplyBehavior : StyledElementBehavior<Control>, IRecipient<SelectedTextMessage>
{
	#region Properties
	/// <summary>
	/// Identifier of the file that the associated control shows; <c>null</c> for a text of no file.
	/// </summary>
	public Guid? FileId
	{
		get => GetValue(FileIdProperty);
		set => SetValue(FileIdProperty, value);
	}

	/// <summary>
	/// Window whose requests the associated control replies to.
	/// </summary>
	public SelectedTextSource Source
	{
		get => GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="FileId" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Guid?> FileIdProperty = AvaloniaProperty
		.Register<SelectedTextReplyBehavior, Guid?>(name: nameof(FileId));

	/// <summary>
	/// Identifies the <see cref="Source" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<SelectedTextSource> SourceProperty = AvaloniaProperty
		.Register<SelectedTextReplyBehavior, SelectedTextSource>(name: nameof(Source));
	#endregion

	#region Methods
	/// <summary>
	/// Replies with the selected text unless it spans several lines.
	/// </summary>
	public void Receive(SelectedTextMessage message)
	{
		if (message.Source != Source || FindEditor()?
			.TextArea
			.Selection is not { IsEmpty: false, IsMultiline: false } selection)
		{
			return;
		}

		message.Reply(new SelectedText(selection.GetText(), FileId));
	}

	/// <inheritdoc />
	protected override void OnAttachedToVisualTree()
	{
		base.OnAttachedToVisualTree();

		// The editor of a tab out of view leaves the visual tree, so only the shown one replies.
		WeakReferenceMessenger
			.Default
			.RegisterAll(this);
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		base.OnDetachedFromVisualTree();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the editor whose selection counts; <c>null</c> while the behavior is attached to none.
	/// </summary>
	private TextEditorBase? FindEditor() => AssociatedObject switch
	{
		DocumentEditorView view => view.Editor.ActiveEditor,
		TextEditorBase editor => editor,
		_ => null
	};
	#endregion
}
