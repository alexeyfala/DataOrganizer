using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.Search;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.UI.Helpers.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Controls.Text;

/// <summary>
/// <see cref="TextEditor" /> with the settings, commands and zoom common to the text editors and viewers of the application.
/// </summary>
internal abstract class TextEditorBase : TextEditor
{
	#region Properties
	/// <summary>
	/// Text area whose selected text the occurrences show; <c>null</c> for the own one.
	/// </summary>
	public TextArea? OccurrenceSource
	{
		get => GetValue(OccurrenceSourceProperty);
		set => SetValue(OccurrenceSourceProperty, value);
	}

	/// <summary>
	/// Scroll viewer of the text; <c>null</c> until the template is applied.
	/// </summary>
	/// <remarks>
	/// The engine puts the text area into the scroll viewer of its template, while its own reference to it is internal.
	/// </remarks>
	public ScrollViewer? ScrollViewer => TextArea.Parent as ScrollViewer;

	/// <inheritdoc />
	protected override Type StyleKeyOverride { get; } = typeof(TextEditor);
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="OccurrenceSource" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<TextArea?> OccurrenceSourceProperty = AvaloniaProperty
		.Register<TextEditorBase, TextArea?>(name: nameof(OccurrenceSource));
	#endregion

	#region Commands
	/// <summary>
	/// Copies the selected text.
	/// </summary>
	public RelayCommand CopyCommand { get; }

	/// <summary>
	/// Opens the search panel.
	/// </summary>
	public RelayCommand FindCommand { get; }

	/// <summary>
	/// Scrolls to the end and moves the caret to the last line.
	/// </summary>
	public RelayCommand ScrollToEndCommand { get; }

	/// <summary>
	/// Scrolls to the top and moves the caret to the first line.
	/// </summary>
	public RelayCommand ScrollToTopCommand { get; }

	/// <summary>
	/// Selects the whole text.
	/// </summary>
	public RelayCommand SelectAllCommand { get; }

	/// <summary>
	/// Changes the font size by one step in the direction of a spin.
	/// </summary>
	public RelayCommand<SpinEventArgs> SpinCommand { get; }
	#endregion

	#region Data
	/// <summary>
	/// Change of the font size per zoom step.
	/// </summary>
	private const double FontSizeStep = 0.5;

	/// <summary>
	/// Width of the column with the scroll marks at the right edge.
	/// </summary>
	private const double ScrollMarksWidth = 10.0;

	/// <summary>
	/// Width of the gaps before and after the text as a share of the font size.
	/// </summary>
	private const double TextGapRatio = 0.4;

	/// <summary>
	/// Column with the marks of the selected text and the caret along the scroll range.
	/// </summary>
	private readonly ScrollMarkMargin _scrollMarkMargin;
	#endregion

	#region Constructors
	/// <summary>
	/// Sets up the editor with its pauses on the system clock.
	/// </summary>
	protected TextEditorBase() : this(TimeProvider.System)
	{
	}

	/// <summary>
	/// Sets up the font, the margins, the occurrence highlight, the scroll marks and the commands of the editor; the pauses
	/// of the scroll marks run on <paramref name="timeProvider" />.
	/// </summary>
	protected TextEditorBase(TimeProvider timeProvider) : base(new BoundedTextArea())
	{
		FontFamily = new FontFamily("Cascadia Code,Consolas,Menlo,Monospace");

		HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;

		// The scroll bars lie over the content, so a strip under each keeps them clear of the text.
		Padding = new Thickness(
			0.0,
			0.0,
			UiConstants.ScrollBarGutter,
			UiConstants.ScrollBarGutter);

		ShowLineNumbers = true;

		// A cursor of their own, as the line numbers would inherit the I-beam the text area takes on a click.
		TextArea
			.LeftMargins
			.OfType<LineNumberMargin>()
			.Single()
			.Cursor = new Cursor(StandardCursorType.Arrow);

		Options.HighlightCurrentLine = true;

		Options.EnableEmailHyperlinks = false;

		// A scroll to the end leaves the last line at the bottom of the view, not alone at its top. Without room below
		// the text the engine would scroll past it, so the text area takes a text view that never does.
		Options.AllowScrollBelowDocument = false;

		// Without a background the gaps around the text let clicks through, and the caret cannot be put at the line start
		// or end.
		TextArea.Background = Brushes.Transparent;

		// The gaps around the text grow with the zoom, like the line numbers.
		this
			.GetObservable(FontSizeProperty)
			.Subscribe(FontSizeProperty_Changed);

		// The highlight and the scroll marks show the occurrences of the text selected in the source.
		IObservable<TextArea> occurrenceSource = this
			.GetObservable(OccurrenceSourceProperty)
			.Select(x => FollowSelection(x ?? TextArea))
			.Switch();

		TextArea
			.TextView
			.BackgroundRenderers
			.Add(new SelectionOccurrenceRenderer(TextArea, occurrenceSource));

		TextArea
			.TextView
			.BackgroundRenderers
			.Add(new SearchMatchRenderer(this));

		WhitespaceRunSelection.Attach(TextArea);

		_scrollMarkMargin = new ScrollMarkMargin(occurrenceSource, this, timeProvider);

		// The tips of the scroll marks take their styles through the logical tree.
		LogicalChildren.Add(_scrollMarkMargin);

		CopyCommand = new(CopySelection, CanCopySelection);

		FindCommand = new(OpenSearchPanel);

		ScrollToEndCommand = new(ScrollToLastLine);

		ScrollToTopCommand = new(ScrollToFirstLine);

		SelectAllCommand = new(SelectWholeText, CanSelectWholeText);

		SpinCommand = new(Spin);

		// On the tunnel the zoom comes before the scroll viewer inside, which would scroll the text instead.
		this
			.GetObservable(PointerWheelChangedEvent, RoutingStrategies.Tunnel)
			.Subscribe(TextEditorBase_PointerWheelChanged);
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="TemplatedControl.FontSizeProperty" /> changed handler.
	/// </summary>
	private void FontSizeProperty_Changed(double value)
	{
		double gap = value * TextGapRatio;

		TextArea.TextView.Margin = new(gap, 0.0, gap, 0.0);
	}

	/// <summary>
	/// Handler of the search panel shown, which leaves the matches to <see cref="SearchMatchRenderer" />.
	/// </summary>
	private void SearchPanel_AttachedToVisualTree()
	{
		// The panel adds its renderer only after this event; at this priority the job still comes before the next frame.
		Dispatcher
			.UIThread
			.Post(RemovePanelRenderer, DispatcherPriority.Send);
	}

	/// <summary>
	/// Handler of the search panel hidden, which paints the text without the matches.
	/// </summary>
	private void SearchPanel_DetachedFromVisualTree()
	{
		// The panel would repaint it by removing its renderer, which is gone already.
		TextArea
			.TextView
			.InvalidateLayer(KnownLayer.Background);
	}

	/// <summary>
	/// <see cref="InputElement.PointerWheelChangedEvent" /> handler, which zooms on a notch with Ctrl.
	/// </summary>
	private void TextEditorBase_PointerWheelChanged(PointerWheelEventArgs e)
	{
		if (!e
			.KeyModifiers
			.HasFlag(KeyModifiers.Control))
		{
			return;
		}

		e.Handled = true;

		SpinDirection direction;

		switch (e.Delta.Y)
		{
			case > 0: // Wheel Up
				direction = SpinDirection.Increase;
				break;

			case < 0: // Wheel Down
				direction = SpinDirection.Decrease;
				break;

			default:
				return;
		}

		Zoom(direction);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override Size ArrangeOverride(Size finalSize)
	{
		double textWidth = Math.Max(0.0, finalSize.Width - ScrollMarksWidth);

		foreach (Visual child in VisualChildren)
		{
			if (child is not Layoutable layoutable)
			{
				continue;
			}

			layoutable.Arrange(layoutable == _scrollMarkMargin
				? new Rect(
					x: textWidth,
					y: 0.0,
					width: ScrollMarksWidth,
					height: finalSize.Height)
				: new Rect(
					x: 0.0,
					y: 0.0,
					width: textWidth,
					height: finalSize.Height));
		}

		return finalSize;
	}

	/// <inheritdoc />
	protected override Size MeasureOverride(Size availableSize)
	{
		// The scroll marks take a column of their own right of the scroll bar.
		Size size = base.MeasureOverride(availableSize.WithWidth(Math.Max(0.0, availableSize.Width - ScrollMarksWidth)));

		return size.WithWidth(size.Width + ScrollMarksWidth);
	}

	/// <inheritdoc />
	protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
	{
		base.OnApplyTemplate(e);

		// A template replaces all the visual children, the scroll marks included.
		VisualChildren.Add(_scrollMarkMargin);

		// The engine makes a new search panel with each template.
		SearchPanel searchPanel = SearchPanel;

		Observable
			.FromEventPattern<VisualTreeAttachmentEventArgs>(
				x => searchPanel.AttachedToVisualTree += x,
				x => searchPanel.AttachedToVisualTree -= x)
			.Subscribe(_ => SearchPanel_AttachedToVisualTree());

		Observable
			.FromEventPattern<VisualTreeAttachmentEventArgs>(
				x => searchPanel.DetachedFromVisualTree += x,
				x => searchPanel.DetachedFromVisualTree -= x)
			.Subscribe(_ => SearchPanel_DetachedFromVisualTree());
	}

	/// <inheritdoc />
	protected override AutomationPeer OnCreateAutomationPeer() => new TextEditorAutomationPeer(this);
	#endregion

	#region Helpers
	/// <summary>
	/// Sends the text area at once and again at each change of its selection.
	/// </summary>
	private static IObservable<TextArea> FollowSelection(TextArea textArea)
	{
		return Observable
			.FromEventPattern<EventHandler, EventArgs>(
				x => textArea.SelectionChanged += x,
				x => textArea.SelectionChanged -= x)
			.Select(_ => textArea)
			.StartWith(textArea);
	}

	/// <summary>
	/// Validates <see cref="CopyCommand" />.
	/// </summary>
	private bool CanCopySelection()
	{
		return TextArea
			.Selection
			.Length > 0;
	}

	/// <summary>
	/// Validates <see cref="SelectAllCommand" />.
	/// </summary>
	private bool CanSelectWholeText() => Document is { TextLength: > 0 };

	/// <summary>
	/// Executes <see cref="ApplicationCommands.Copy" /> on the text area.
	/// </summary>
	private void CopySelection()
	{
		ApplicationCommands
			.Copy
			.Execute(null, TextArea);
	}

	/// <summary>
	/// Executes <see cref="ApplicationCommands.Find" /> on the text area.
	/// </summary>
	private void OpenSearchPanel()
	{
		ApplicationCommands
			.Find
			.Execute(null, TextArea);
	}

	/// <summary>
	/// Removes the renderer of the matches that the open search panel has added to the text view.
	/// </summary>
	private void RemovePanelRenderer()
	{
		IList<IBackgroundRenderer> renderers = TextArea
			.TextView
			.BackgroundRenderers;

		// The type of the renderer is internal, so its namespace tells it.
		if (renderers.FirstOrDefault(static x => x.GetType().Namespace == typeof(SearchPanel).Namespace) is { } renderer)
		{
			renderers.Remove(renderer);
		}
	}

	/// <summary>
	/// Scrolls to the top and moves the caret to the first line.
	/// </summary>
	private void ScrollToFirstLine()
	{
		ScrollToHome();

		TextArea
			.Caret
			.Position = new(line: 0, column: 0);
	}

	/// <summary>
	/// Scrolls to the end and moves the caret to the last line.
	/// </summary>
	private void ScrollToLastLine()
	{
		ScrollToEnd();

		TextArea
			.Caret
			.Position = new(line: LineCount, column: 0);
	}

	/// <summary>
	/// Selects the whole text.
	/// </summary>
	private void SelectWholeText()
	{
		if (Document is not { } document)
		{
			return;
		}

		Select(0, document.TextLength);
	}

	/// <summary>
	/// Handles <see cref="Spinner.Spin" /> event.
	/// </summary>
	private void Spin(SpinEventArgs? e)
	{
		if (e is null)
		{
			return;
		}

		Zoom(e.Direction);
	}

	/// <summary>
	/// Changes the font size by one step, keeping it within the limits.
	/// </summary>
	private void Zoom(SpinDirection direction)
	{
		double value = direction switch
		{
			SpinDirection.Increase => FontSize + FontSizeStep,
			SpinDirection.Decrease => FontSize - FontSizeStep,
			_ => throw new ArgumentOutOfRangeException(nameof(direction))
		};

		if (value is < FileEditorState.MinFontSize or > FileEditorState.MaxFontSize)
		{
			return;
		}

		// The current value keeps the binding that carries the size to the owner of the editor.
		SetCurrentValue(FontSizeProperty, value);
	}
	#endregion
}
