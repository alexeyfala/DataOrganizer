using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.Helpers.Views;
using DataOrganizer.UI.Interfaces;
using System;
using System.ComponentModel;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace DataOrganizer.UI.Views;

/// <summary>
/// Field of a record of a dataset that shows its value, which may be hidden, and its note.
/// </summary>
internal sealed partial class DatasetFieldView : UserControl, IHighlightable
{
	#region Properties
	/// <summary>
	/// Text output area color, used for color animation.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public Brush? AreaBrush
	{
		get => GetValue(AreaBrushProperty);
		set => SetValue(AreaBrushProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the user can hide <see cref="Text" />.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public bool CanHide
	{
		get => GetValue(CanHideProperty);
		set => SetValue(CanHideProperty, value);
	}

	/// <inheritdoc cref="IClipboardTextWriter" />
	public IClipboardTextWriter? ClipboardWriter
	{
		get => GetValue(ClipboardWriterProperty);
		set => SetValue(ClipboardWriterProperty, value);
	}

	/// <summary>
	/// A brush filled with the colour parsed from the text.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public Brush? ColorSampleBrush
	{
		get => GetValue(ColorSampleBrushProperty);
		set => SetValue(ColorSampleBrushProperty, value);
	}

	/// <summary>
	/// Command that copies a value which <see cref="IsWithheld" /> keeps out of the field; its parameter is the data context.
	/// </summary>
	public ICommand? CopyWithheldCommand
	{
		get => GetValue(CopyWithheldCommandProperty);
		set => SetValue(CopyWithheldCommandProperty, value);
	}

	/// <summary>
	/// Text to display: equals <see cref="Text" /> normally, or the mask of <see cref="SecretMask" /> while
	/// <see cref="IsHidden" /> or <see cref="IsWithheld" /> is <c>True</c>.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public string? DisplayText
	{
		get => GetValue(DisplayTextProperty);
		set => SetValue(DisplayTextProperty, value);
	}

	/// <summary>
	/// Signal of the records to highlight; a one-shot animation of <see cref="AreaBrush" /> plays for the record of the
	/// view.
	/// </summary>
	public IObservable<object>? HighlightSignal
	{
		get => GetValue(HighlightSignalProperty);
		set => SetValue(HighlightSignalProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the value in <see cref="Text" /> is a color.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public bool IsColor
	{
		get => GetValue(IsColorProperty);
		set => SetValue(IsColorProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the <see cref="Text" /> value should be hidden.
	/// </summary>
	public bool IsHidden
	{
		get => GetValue(IsHiddenProperty);
		set => SetValue(IsHiddenProperty, value);
	}

	/// <summary>
	/// Command to detect when the user has manually changed <see cref="IsHidden" />.
	/// </summary>
	public ICommand? IsHiddenChangedCommand
	{
		get => GetValue(IsHiddenChangedCommandProperty);
		set => SetValue(IsHiddenChangedCommandProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the value in <see cref="Text" />, or the one kept out of the field, is a hyperlink.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public bool IsHyperlink
	{
		get => GetValue(IsHyperlinkProperty);
		set => SetValue(IsHyperlinkProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the visual control for <see cref="Note" /> should be visible.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public bool IsNoteVisible
	{
		get => GetValue(IsNoteVisibleProperty);
		set => SetValue(IsNoteVisibleProperty, value);
	}

	/// <summary>
	/// <c>True</c> when <see cref="ToggleWithheldCommand" /> can show and hide the value.
	/// </summary>
	public bool IsSecret
	{
		get => GetValue(IsSecretProperty);
		set => SetValue(IsSecretProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the content is sensitive: a copy of it, and of its note, carries the clipboard sensitivity markers.
	/// </summary>
	public bool IsSensitive
	{
		get => GetValue(IsSensitiveProperty);
		set => SetValue(IsSensitiveProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the value is hidden and stays out of the field: the mask shows while <see cref="Text" /> is empty.
	/// </summary>
	public bool IsWithheld
	{
		get => GetValue(IsWithheldProperty);
		set => SetValue(IsWithheldProperty, value);
	}

	/// <summary>
	/// <c>True</c> when a value kept out of the field by <see cref="IsWithheld" /> is a hyperlink.
	/// </summary>
	public bool IsWithheldLink
	{
		get => GetValue(IsWithheldLinkProperty);
		set => SetValue(IsWithheldLinkProperty, value);
	}

	/// <summary>
	/// Address that the link leads to; <c>null</c> while <see cref="Text" /> is no link.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	public Uri? LinkAddress
	{
		get => GetValue(LinkAddressProperty);
		set => SetValue(LinkAddressProperty, value);
	}

	/// <summary>
	/// The note attached to the record.
	/// </summary>
	public string? Note
	{
		get => GetValue(NoteProperty);
		set => SetValue(NoteProperty, value);
	}

	/// <inheritdoc cref="NoteView.NoteName" />
	public string? NoteName
	{
		get => GetValue(NoteNameProperty);
		set => SetValue(NoteNameProperty, value);
	}

	/// <inheritdoc cref="NoteView.ObjectId" />
	public Guid? ObjectId
	{
		get => GetValue(ObjectIdProperty);
		set => SetValue(ObjectIdProperty, value);
	}

	/// <summary>
	/// Command that follows the link of <see cref="IsWithheldLink" />; its parameter is the data context.
	/// </summary>
	public ICommand? OpenWithheldLinkCommand
	{
		get => GetValue(OpenWithheldLinkCommandProperty);
		set => SetValue(OpenWithheldLinkCommandProperty, value);
	}

	/// <summary>
	/// The value shown in the field.
	/// </summary>
	public string? Text
	{
		get => GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	/// <summary>
	/// <see cref="InputElement.DoubleTapped" /> event handler of <see cref="TextBlock" />.
	/// </summary>
	public ICommand? TextBlockDoubleTappedCommand
	{
		get => GetValue(TextBlockDoubleTappedCommandProperty);
		set => SetValue(TextBlockDoubleTappedCommandProperty, value);
	}

	/// <summary>
	/// Command that shows and hides a value which <see cref="IsWithheld" /> keeps out of the field; its parameter is the data
	/// context.
	/// </summary>
	public ICommand? ToggleWithheldCommand
	{
		get => GetValue(ToggleWithheldCommandProperty);
		set => SetValue(ToggleWithheldCommandProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="AreaBrush" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Brush?> AreaBrushProperty = AvaloniaProperty
		.Register<DatasetFieldView, Brush?>(name: nameof(AreaBrush));

	/// <summary>
	/// Identifies the <see cref="CanHide" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> CanHideProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(CanHide));

	/// <summary>
	/// Identifies the <see cref="ClipboardWriter" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IClipboardTextWriter?> ClipboardWriterProperty = AvaloniaProperty
		.Register<DatasetFieldView, IClipboardTextWriter?>(name: nameof(ClipboardWriter));

	/// <summary>
	/// Identifies the <see cref="ColorSampleBrush" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Brush?> ColorSampleBrushProperty = AvaloniaProperty
		.Register<DatasetFieldView, Brush?>(name: nameof(ColorSampleBrush));

	/// <summary>
	/// Identifies the <see cref="CopyWithheldCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> CopyWithheldCommandProperty = AvaloniaProperty
		.Register<DatasetFieldView, ICommand?>(name: nameof(CopyWithheldCommand));

	/// <summary>
	/// Identifies the <see cref="DisplayText" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> DisplayTextProperty = AvaloniaProperty
		.Register<DatasetFieldView, string?>(name: nameof(DisplayText));

	/// <summary>
	/// Identifies the <see cref="HighlightSignal" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IObservable<object>?> HighlightSignalProperty = AvaloniaProperty
		.Register<DatasetFieldView, IObservable<object>?>(name: nameof(HighlightSignal));

	/// <summary>
	/// Identifies the <see cref="IsColor" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsColorProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsColor));

	/// <summary>
	/// Identifies the <see cref="IsHiddenChangedCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> IsHiddenChangedCommandProperty = AvaloniaProperty
		.Register<DatasetFieldView, ICommand?>(name: nameof(IsHiddenChangedCommand));

	/// <summary>
	/// Identifies the <see cref="IsHidden" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsHiddenProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsHidden));

	/// <summary>
	/// Identifies the <see cref="IsHyperlink" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsHyperlinkProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsHyperlink));

	/// <summary>
	/// Identifies the <see cref="IsNoteVisible" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsNoteVisibleProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsNoteVisible));

	/// <summary>
	/// Identifies the <see cref="IsSecret" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsSecretProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsSecret));

	/// <summary>
	/// Identifies the <see cref="IsSensitive" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsSensitiveProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsSensitive));

	/// <summary>
	/// Identifies the <see cref="IsWithheldLink" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsWithheldLinkProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsWithheldLink));

	/// <summary>
	/// Identifies the <see cref="IsWithheld" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsWithheldProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsWithheld));

	/// <summary>
	/// Identifies the <see cref="LinkAddress" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Uri?> LinkAddressProperty = AvaloniaProperty
		.Register<DatasetFieldView, Uri?>(name: nameof(LinkAddress));

	/// <summary>
	/// Identifies the <see cref="NoteName" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> NoteNameProperty = AvaloniaProperty
		.Register<DatasetFieldView, string?>(name: nameof(NoteName));

	/// <summary>
	/// Identifies the <see cref="Note" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> NoteProperty = AvaloniaProperty
		.Register<DatasetFieldView, string?>(name: nameof(Note));

	/// <summary>
	/// Identifies the <see cref="ObjectId" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<Guid?> ObjectIdProperty = AvaloniaProperty
		.Register<DatasetFieldView, Guid?>(name: nameof(ObjectId));

	/// <summary>
	/// Identifies the <see cref="OpenWithheldLinkCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> OpenWithheldLinkCommandProperty = AvaloniaProperty
		.Register<DatasetFieldView, ICommand?>(name: nameof(OpenWithheldLinkCommand));

	/// <summary>
	/// Identifies the <see cref="TextBlockDoubleTappedCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> TextBlockDoubleTappedCommandProperty = AvaloniaProperty
		.Register<DatasetFieldView, ICommand?>(name: nameof(TextBlockDoubleTappedCommand));

	/// <summary>
	/// Identifies the <see cref="Text" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty
		.Register<DatasetFieldView, string?>(name: nameof(Text));

	/// <summary>
	/// Identifies the <see cref="ToggleWithheldCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> ToggleWithheldCommandProperty = AvaloniaProperty
		.Register<DatasetFieldView, ICommand?>(name: nameof(ToggleWithheldCommand));
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Copies <see cref="Text" /> value to system clipboard, or a value kept out of the field by its own command.
	/// </summary>
	[RelayCommand(CanExecute = nameof(CanCopy))]
	private async Task CopyToClipboardAsync()
	{
		if (IsWithheld)
		{
			CopyWithheldCommand?.Execute(DataContext);

			return;
		}

		if (string.IsNullOrWhiteSpace(Text) || ClipboardWriter is not { } writer)
		{
			return;
		}

		if (!await writer
			.WriteTextAsync(Text, IsSensitive)
			.ConfigureAwait(true))
		{
			return;
		}

		// Not awaited: the command would keep the button disabled while the pulse plays.
		BrushAnimations.StartHighlight(() => AreaBrush);
	}
	#endregion

	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _disposables = [];
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetFieldView" /> class.
	/// </summary>
	public DatasetFieldView() => InitializeComponent();
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="HighlightSignal" /> <see cref="IObserver{T}.OnNext" /> handler.
	/// </summary>
	private void HighlightSignal_OnNext(object record) => BrushAnimations.StartHighlight(() => AreaBrush);

	/// <summary>
	/// <see cref="IsHiddenProperty" /> changed handler.
	/// </summary>
	private void IsHiddenProperty_Changed(bool value)
	{
		UpdateDisplayText();

		SetColorSampleBrush(Text);
	}

	/// <summary>
	/// <see cref="IsWithheldProperty" /> changed handler.
	/// </summary>
	private void IsWithheldProperty_Changed(bool value)
	{
		CopyToClipboardCommand.NotifyCanExecuteChanged();

		UpdateLink();

		UpdateDisplayText();
	}

	/// <summary>
	/// <see cref="NoteProperty" /> changed handler.
	/// </summary>
	private void NoteProperty_Changed(string? value) => IsNoteVisible = !string.IsNullOrWhiteSpace(value);

	/// <summary>
	/// <see cref="TextProperty" /> changed handler.
	/// </summary>
	private void TextProperty_Changed(string? value)
	{
		CopyToClipboardCommand.NotifyCanExecuteChanged();

		UpdateLink();

		IsColor = value.IsHtmlColorFormat();

		UpdateDisplayText();

		SetColorSampleBrush(value);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Plays a single highlight pulse on <see cref="AreaBrush" />.
	/// </summary>
	public void PulseHighlight() => BrushAnimations.StartHighlight(() => AreaBrush);

	/// <inheritdoc />
	protected override void OnLoaded(RoutedEventArgs e)
	{
		base.OnLoaded(e);

		CanHide = BindingOperations.GetBindingExpressionBase(this, IsHiddenProperty) is not null;

		this
			.GetObservable(IsHiddenProperty)
			.Subscribe(IsHiddenProperty_Changed)
			.DisposeWith(_disposables);

		this
			.GetObservable(IsWithheldProperty)
			.Subscribe(IsWithheldProperty_Changed)
			.DisposeWith(_disposables);

		this
			.GetObservable(IsWithheldLinkProperty)
			.Subscribe(_ => UpdateLink())
			.DisposeWith(_disposables);

		this
			.GetObservable(HighlightSignalProperty)
			.Select(static x => x ?? Observable.Never<object>())
			.Switch()
			.Where(x => ReferenceEquals(x, DataContext))
			.Subscribe(HighlightSignal_OnNext)
			.DisposeWith(_disposables);

		this
			.GetObservable(NoteProperty)
			.Subscribe(NoteProperty_Changed)
			.DisposeWith(_disposables);

		this
			.GetObservable(TextProperty)
			.Subscribe(TextProperty_Changed)
			.DisposeWith(_disposables);
	}

	/// <inheritdoc />
	protected override void OnUnloaded(RoutedEventArgs e)
	{
		base.OnUnloaded(e);

		// Clear, not Dispose: the next OnLoaded subscribes into the same _disposables.
		_disposables.Clear();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="CopyToClipboardCommand" />.
	/// </summary>
	private bool CanCopy() => IsWithheld ? CopyWithheldCommand is not null : !string.IsNullOrWhiteSpace(Text);

	/// <summary>
	/// Sets <see cref="ColorSampleBrush" /> from string value.
	/// </summary>
	private void SetColorSampleBrush(string? text)
	{
		ColorSampleBrush = IsColor && text is not null
			? SolidColorBrush.Parse(text)
			: null;
	}

	/// <summary>
	/// Recomputes <see cref="DisplayText" /> from <see cref="Text" /> and the hidden state of the value.
	/// </summary>
	private void UpdateDisplayText() => DisplayText = IsWithheld ? SecretMask.Text : SecretMask.Apply(Text, IsHidden);

	/// <summary>
	/// Recomputes <see cref="LinkAddress" /> from <see cref="Text" />, and <see cref="IsHyperlink" /> from it or from what is
	/// known of a value kept out of the field.
	/// </summary>
	private void UpdateLink()
	{
		LinkAddress = Text is { } text && text.IsUriFormat() ? new Uri(text) : null;

		IsHyperlink = IsWithheld ? IsWithheldLink : LinkAddress is not null;
	}
	#endregion
}
