using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Extensions.Views;
using System;
using System.ComponentModel;

namespace DataOrganizer.UI.Views;

/// <summary>
/// Icon of the note of an object that shows the note in a popup.
/// </summary>
internal sealed partial class NoteView : UserControl
{
	#region Properties
	/// <summary>
	/// Plain text shown in the popup.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public string? DisplayedNote
	{
		get => GetValue(DisplayedNoteProperty);
		set => SetValue(DisplayedNoteProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the note is encrypted: a tooltip is shown instead of the popup.
	/// </summary>
	public bool IsLocked
	{
		get => GetValue(IsLockedProperty);
		set => SetValue(IsLockedProperty, value);
	}

	/// <summary>
	/// Controls the display of the note popup.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public bool IsNoteOpen
	{
		get => GetValue(IsNoteOpenProperty);
		set => SetValue(IsNoteOpenProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the note is sensitive: a copy of it carries the clipboard sensitivity markers.
	/// </summary>
	public bool IsSensitive
	{
		get => GetValue(IsSensitiveProperty);
		set => SetValue(IsSensitiveProperty, value);
	}

	/// <summary>
	/// Note in plain text, used when <see cref="NoteReader" /> is not set.
	/// </summary>
	public string? Note
	{
		get => GetValue(NoteProperty);
		set => SetValue(NoteProperty, value);
	}

	/// <summary>
	/// An object the note belongs to, passed to <see cref="NoteReader" />.
	/// </summary>
	public ExplorerItemDtoBase? NoteItem
	{
		get => GetValue(NoteItemProperty);
		set => SetValue(NoteItemProperty, value);
	}

	/// <summary>
	/// Name of the object the note belongs to, shown in the header of the popup.
	/// </summary>
	public string? NoteName
	{
		get => GetValue(NoteNameProperty);
		set => SetValue(NoteNameProperty, value);
	}

	/// <summary>
	/// What the note belongs to, such as a record of a dataset, when it is no object of the tree.
	/// </summary>
	public object? NoteOwner
	{
		get => GetValue(NoteOwnerProperty);
		set => SetValue(NoteOwnerProperty, value);
	}

	/// <inheritdoc cref="INoteReader" />
	public INoteReader? NoteReader
	{
		get => GetValue(NoteReaderProperty);
		set => SetValue(NoteReaderProperty, value);
	}

	/// <summary>
	/// Identifier of the object whose note it is, or of the dataset that holds the record with the note.
	/// </summary>
	public Guid? ObjectId
	{
		get => GetValue(ObjectIdProperty);
		set => SetValue(ObjectIdProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="DisplayedNote" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> DisplayedNoteProperty = AvaloniaProperty
		.Register<NoteView, string?>(name: nameof(DisplayedNote));

	/// <summary>
	/// Identifies the <see cref="IsLocked" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsLockedProperty = AvaloniaProperty
		.Register<NoteView, bool>(name: nameof(IsLocked));

	/// <summary>
	/// Identifies the <see cref="IsNoteOpen" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsNoteOpenProperty = AvaloniaProperty
		.Register<NoteView, bool>(name: nameof(IsNoteOpen));

	/// <summary>
	/// Identifies the <see cref="IsSensitive" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsSensitiveProperty = AvaloniaProperty
		.Register<NoteView, bool>(name: nameof(IsSensitive));

	/// <summary>
	/// Identifies the <see cref="NoteItem" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ExplorerItemDtoBase?> NoteItemProperty = AvaloniaProperty
		.Register<NoteView, ExplorerItemDtoBase?>(name: nameof(NoteItem));

	/// <summary>
	/// Identifies the <see cref="NoteName" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> NoteNameProperty = AvaloniaProperty
		.Register<NoteView, string?>(name: nameof(NoteName));

	/// <summary>
	/// Identifies the <see cref="NoteOwner" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<object?> NoteOwnerProperty = AvaloniaProperty
		.Register<NoteView, object?>(name: nameof(NoteOwner));

	/// <summary>
	/// Identifies the <see cref="Note" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> NoteProperty = AvaloniaProperty
		.Register<NoteView, string?>(name: nameof(Note));

	/// <summary>
	/// Identifies the <see cref="NoteReader" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<INoteReader?> NoteReaderProperty = AvaloniaProperty
		.Register<NoteView, INoteReader?>(name: nameof(NoteReader));

	/// <summary>
	/// Identifies the <see cref="ObjectId" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Guid?> ObjectIdProperty = AvaloniaProperty
		.Register<NoteView, Guid?>(name: nameof(ObjectId));
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// <see cref="Popup.Closed" /> event handler of the note popup.
	/// </summary>
	/// <remarks>
	/// The plain text and the place in it are kept only while the popup is open.
	/// </remarks>
	[RelayCommand]
	private void NoteClosed()
	{
		DisplayedNote = null;

		NoteScroller.Offset = default;
	}

	/// <summary>
	/// <see cref="InputElement.PointerEntered" /> event handler of control for "Note".
	/// </summary>
	/// <remarks>
	/// The hover delay and the pointer check are handled by <c>PointerHoverCommandBehavior</c>.
	/// </remarks>
	[RelayCommand]
	private void NotePointerEntered() => Open();
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteView" /> class.
	/// </summary>
	public NoteView() => InitializeComponent();
	#endregion

	#region Methods
	/// <summary>
	/// Opens the note with a piece of it selected and in view; a locked note stays closed.
	/// </summary>
	public void ShowPlace(TextPlace place)
	{
		Open();

		// The popup scrolls only once its first layout has ended.
		Dispatcher
			.UIThread
			.Post(() => Select(place), DispatcherPriority.Loaded);
	}

	/// <inheritdoc />
	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);

		// The popup outlives the icon it hangs on: only a removed target closes it, not a hidden one, nor one that a list has
		// reused for another object.
		if ((change.Property == IsLockedProperty && IsLocked)
			|| change.Property == NoteItemProperty
			|| change.Property == NoteOwnerProperty)
		{
			IsNoteOpen = false;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the note and shows it in the popup, unless it is locked or empty.
	/// </summary>
	private void Open()
	{
		if (IsLocked)
		{
			return;
		}

		DisplayedNote = NoteReader is { } reader
			? reader.ReadNote(NoteItem)
			: Note;

		if (string.IsNullOrWhiteSpace(DisplayedNote))
		{
			return;
		}

		IsNoteOpen = true;
	}

	/// <summary>
	/// Selects a piece of the open note, scrolls the popup to its start and gives the text the keyboard focus.
	/// </summary>
	private void Select(TextPlace place)
	{
		TextPlace shown = NoteText
			.Inlines!
			.FindShownPlace(place);

		// The text keeps a selection only while it has the focus.
		NoteText.Focus();

		NoteText.SelectionStart = shown.Start;

		NoteText.SelectionEnd = shown.Start + shown.Length;

		Rect start = NoteText
			.TextLayout
			.HitTestTextPosition(shown.Start);

		double middle = NoteScroller.Viewport.Height / 2.0;

		NoteScroller.Offset = new Vector(0.0, start.Center.Y - middle);
	}
	#endregion
}
