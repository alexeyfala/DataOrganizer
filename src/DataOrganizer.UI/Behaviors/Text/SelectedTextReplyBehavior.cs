using Avalonia.Xaml.Interactivity;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.Views;

namespace DataOrganizer.UI.Behaviors.Text;

/// <summary>
/// Replies to <see cref="SelectedTextMessage" /> with the text selected in the active half of the associated editor while
/// the editor is shown.
/// </summary>
internal sealed class SelectedTextReplyBehavior : StyledElementBehavior<DocumentEditorView>, IRecipient<SelectedTextMessage>
{
	#region Methods
	/// <summary>
	/// Replies with the selected text unless it spans several lines.
	/// </summary>
	public void Receive(SelectedTextMessage message)
	{
		if (AssociatedObject?.Editor.ActiveEditor.TextArea.Selection is not { IsEmpty: false, IsMultiline: false } selection)
		{
			return;
		}

		message.Reply(selection.GetText());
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
}
