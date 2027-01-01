using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Extensions.Views;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Messages.Documents;
using System;

namespace DataOrganizer.UI.Behaviors.Text;

/// <summary>
/// Closes the associated <see cref="Popup" /> of a note on the keys of the content search; pressed inside the popup, they
/// show the search with the text selected in the note.
/// </summary>
internal sealed class SearchNoteTextBehavior : OpenPopupKeysBehaviorBase
{
	#region Properties
	/// <inheritdoc cref="SelectedText.ObjectId" />
	public Guid? ObjectId
	{
		get => GetValue(ObjectIdProperty);
		set => SetValue(ObjectIdProperty, value);
	}

	/// <summary>
	/// Control that shows the text of the note.
	/// </summary>
	public SelectableTextBlock? TextBlock
	{
		get => GetValue(TextBlockProperty);
		set => SetValue(TextBlockProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="ObjectId" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Guid?> ObjectIdProperty = AvaloniaProperty
		.Register<SearchNoteTextBehavior, Guid?>(name: nameof(ObjectId));

	/// <summary>
	/// Identifies the <see cref="TextBlock" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<SelectableTextBlock?> TextBlockProperty = AvaloniaProperty
		.Register<SearchNoteTextBehavior, SelectableTextBlock?>(name: nameof(TextBlock));
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override TopLevel? FindKeySource(Popup popup)
	{
		// The top level of a note inside another popup is that popup, which the keys pass by while the focus is in the window.
		return popup.FindLogicalAncestorOfType<Window>();
	}

	/// <inheritdoc />
	protected override void TakeKey(Popup popup, KeyEventArgs e)
	{
		if (!UiConstants.ContentSearchGesture.Matches(e))
		{
			return;
		}

		bool isInside = popup.Child is { } child && InputSourceHelper.IsFromVisualSubtree(child, e.Source);

		// Read first, as the closing takes the text out of the popup.
		SelectedText? selected = FindSelectedText();

		popup.Close();

		// Keys pressed elsewhere are for the window, which knows the selection of its own text.
		if (!isInside)
		{
			return;
		}

		e.Handled = true;

		WeakReferenceMessenger
			.Default
			.Send(new ShowContentSearchMessage(selected));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the text selected inside one line of the note; <c>null</c> without such a selection.
	/// </summary>
	private SelectedText? FindSelectedText()
	{
		return TextBlock?.GetSelectedText() is { Length: > 0 } text && !text.AsSpan().ContainsAny('\r', '\n')
			? new SelectedText(text, ObjectId)
			: null;
	}
	#endregion
}
