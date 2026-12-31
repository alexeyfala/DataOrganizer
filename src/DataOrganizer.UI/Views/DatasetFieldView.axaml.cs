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
	/// <c>True</c> when the value in <see cref="Text" /> is a hyperlink.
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
	/// Identifies the <see cref="IsSensitive" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsSensitiveProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsSensitive));

	/// <summary>
	/// Identifies the <see cref="IsWithheld" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsWithheldProperty = AvaloniaProperty
		.Register<DatasetFieldView, bool>(name: nameof(IsWithheld));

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
	/// Identifies the <see cref="TextBlockDoubleTappedCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> TextBlockDoubleTappedCommandProperty = AvaloniaProperty
		.Register<DatasetFieldView, ICommand?>(name: nameof(TextBlockDoubleTappedCommand));

	/// <summary>
	/// Identifies the <see cref="Text" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty
		.Register<DatasetFieldView, string?>(name: nameof(Text));
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Copies <see cref="Text" /> value to system clipboard.
	/// </summary>
	[RelayCommand(CanExecute = nameof(HasText))]
	private async Task CopyToClipboardAsync()
	{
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
	/// <see cref="NoteProperty" /> changed handler.
	/// </summary>
	private void NoteProperty_Changed(string? value) => IsNoteVisible = !string.IsNullOrWhiteSpace(value);

	/// <summary>
	/// <see cref="TextProperty" /> changed handler.
	/// </summary>
	private void TextProperty_Changed(string? value)
	{
		CopyToClipboardCommand.NotifyCanExecuteChanged();

		IsHyperlink = value.IsUriFormat();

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
			.Subscribe(_ => UpdateDisplayText())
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
	/// Returns <c>True</c> if <see cref="Text" /> is not null.
	/// </summary>
	private bool HasText() => !string.IsNullOrWhiteSpace(Text);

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
	#endregion
}
