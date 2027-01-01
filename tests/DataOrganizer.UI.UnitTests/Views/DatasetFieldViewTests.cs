using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Security.Helpers;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.Views;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="DatasetFieldView" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetFieldViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="DatasetFieldView.CopyToClipboardCommand" />: a value kept out of the field is copied by its own command, which
	/// gets the record of the field.
	/// </summary>
	[AvaloniaTest]
	public void CopyToClipboardCommand_Hands_A_Withheld_Value_Over()
	{
		// Arrange
		object record = new();

		List<object?> copied = [];

		DatasetFieldView sut = new()
		{
			CopyWithheldCommand = new RelayCommand<object?>(copied.Add),
			DataContext = record,
			IsWithheld = true
		};

		Window window = HeadlessWindow.Show(sut);

		// Act
		window.Click(sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(static x => x.IsEffectivelyVisible));

		// Assert
		copied
			.Should()
			.Equal(record);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.CopyToClipboardCommand" />: the copy button stays available while the field pulses after
	/// a copy.
	/// </summary>
	[AvaloniaTest]
	public void CopyToClipboardCommand_Leaves_The_Button_Enabled_While_The_Field_Pulses()
	{
		// Arrange
		string text = RandomString.Create(16);

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		writer
			.WriteTextAsync(text, isSensitive: false)
			.Returns(true);

		DatasetFieldView sut = new()
		{
			ClipboardWriter = writer,
			Text = text
		};

		// Act
		sut
			.CopyToClipboardCommand
			.Execute(null);

		bool canCopy = sut
			.CopyToClipboardCommand
			.CanExecute(null);

		// Assert
		canCopy
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetFieldView.CopyToClipboardCommand" />: the text goes to the clipboard writer
	/// together with its sensitivity.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyToClipboardCommand_Passes_The_Text_And_Its_Sensitivity_To_The_Writer([Values] bool isSensitive)
	{
		// Arrange
		string text = RandomString.Create(16);

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		DatasetFieldView sut = new()
		{
			ClipboardWriter = writer,
			IsSensitive = isSensitive,
			Text = text
		};

		// Act
		await sut
			.CopyToClipboardCommand
			.ExecuteAsync(null);

		// Assert
		await writer
			.Received(1)
			.WriteTextAsync(text, isSensitive);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.CopyToClipboardCommand" />: the field pulses only when the clipboard took the text.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyToClipboardCommand_Pulses_The_Field_Only_After_The_Write([Values] bool isWritten)
	{
		// Arrange
		string text = RandomString.Create(16);

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		writer
			.WriteTextAsync(text, isSensitive: false)
			.Returns(isWritten);

		DatasetFieldView sut = new()
		{
			ClipboardWriter = writer,
			Text = text
		};

		// Act
		await sut
			.CopyToClipboardCommand
			.ExecuteAsync(null);

		// The pulse puts a brush of its own under the field before it plays.
		bool isPulsed = sut.AreaBrush is not null;

		// Assert
		isPulsed
			.Should()
			.Be(isWritten);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.CopyToClipboardCommand" />: a blank text never reaches the clipboard.
	/// </summary>
	[AvaloniaTest]
	public async Task CopyToClipboardCommand_Skips_A_Blank_Text()
	{
		// Arrange
		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		DatasetFieldView sut = new()
		{
			ClipboardWriter = writer,
			Text = "   "
		};

		// Act
		await sut
			.CopyToClipboardCommand
			.ExecuteAsync(null);

		// Assert
		await writer
			.DidNotReceive()
			.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="DatasetFieldView.DisplayText" />: a hidden text shows the same mask whatever its length.
	/// </summary>
	[AvaloniaTest]
	public void DisplayText_Hides_The_Length_Of_A_Hidden_Text()
	{
		// Arrange
		DatasetFieldView sut = new()
		{
			IsHidden = true,
			Text = "a"
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		string? maskOfShortText = sut.DisplayText;

		// Act
		sut.Text = RandomString.Create(40);

		// Assert
		sut.DisplayText
			.Should()
			.Be(maskOfShortText)
			.And
			.NotBeNullOrEmpty();
	}

	/// <summary>
	/// <see cref="DatasetFieldView.DisplayText" />: the field is named for UI Automation by the text it shows, a sensitive
	/// one too.
	/// </summary>
	[AvaloniaTest]
	public void DisplayText_Names_The_Field_For_UI_Automation([Values] bool isSensitive)
	{
		// Arrange
		string text = RandomString.Create(16);

		DatasetFieldView sut = new()
		{
			IsSensitive = isSensitive,
			Text = text
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		string name = ControlAutomationPeer
			.CreatePeerForElement(sut)
			.GetName();

		// Assert
		name
			.Should()
			.Be(text);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.DisplayText" />: an empty hidden text shows no mask.
	/// </summary>
	[AvaloniaTest]
	public void DisplayText_Shows_No_Mask_For_An_Empty_Text()
	{
		// Arrange
		DatasetFieldView sut = new()
		{
			IsHidden = true,
			Text = string.Empty
		};

		Window window = new()
		{
			Content = sut
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.DisplayText
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetFieldView.DisplayText" />: a text that is not hidden is shown as it is.
	/// </summary>
	[AvaloniaTest]
	public void DisplayText_Shows_The_Text_That_Is_Not_Hidden()
	{
		// Arrange
		string text = RandomString.Create(16);

		DatasetFieldView sut = new()
		{
			Text = text
		};

		Window window = new()
		{
			Content = sut
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.DisplayText
			.Should()
			.Be(text);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsHidden" />: the toggle keeps the value while the view is out of the tree.
	/// </summary>
	[AvaloniaTest]
	public void IsHidden_Keeps_The_Toggle_On_While_The_View_Is_Out_Of_The_Tree()
	{
		// Arrange
		DatasetFieldView sut = new()
		{
			IsHidden = true
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		ToggleButton toggle = sut
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.Single(static x => x is not BoundToggleButton);

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		toggle.IsChecked
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsHidden" />: neither the field nor an element inside gives UI Automation a hidden value
	/// or its mask, a plain text or a link.
	/// </summary>
	[AvaloniaTest]
	public void IsHidden_Keeps_The_Value_And_The_Mask_Out_Of_The_Elements_Inside([Values] bool isHyperlink)
	{
		// Arrange
		string text = isHyperlink
			? $"https://example.com/{RandomString.Create(16)}"
			: RandomString.Create(16);

		string mask = SecretMask.Apply(text, isHidden: true)!;

		DatasetFieldView sut = new()
		{
			IsHidden = true,
			Text = text
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		string?[] names =
		[
			.. sut
				.GetVisualDescendants()
				.OfType<Control>()
				.Prepend(sut)
				.Select(static x => ControlAutomationPeer
					.CreatePeerForElement(x)
					.GetName())
		];

		// Assert (the mask shows on the screen).
		sut.DisplayText
			.Should()
			.Be(mask);

		names
			.Should()
			.NotContain(x => x != null && (x.Contains(text) || x.Contains(mask)));
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsHidden" />: every hidden field is named for UI Automation by the same words.
	/// </summary>
	[AvaloniaTest]
	public void IsHidden_Names_Every_Hidden_Field_Alike()
	{
		// Arrange
		DatasetFieldView first = new()
		{
			IsHidden = true,
			Text = RandomString.Create(16)
		};

		DatasetFieldView second = new()
		{
			IsHidden = true,
			Text = RandomString.Create(16)
		};

		Window window = new()
		{
			Content = new StackPanel
			{
				Children =
				{
					first,
					second
				}
			}
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		string firstName = ControlAutomationPeer
			.CreatePeerForElement(first)
			.GetName();

		string secondName = ControlAutomationPeer
			.CreatePeerForElement(second)
			.GetName();

		// Assert
		firstName
			.Should()
			.NotBeNullOrEmpty()
			.And
			.NotContain(first.Text!)
			.And
			.NotBe(first.DisplayText);

		secondName
			.Should()
			.Be(firstName);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsHidden" />: the tooltip of a trimmed text is off only for a hidden value, in a sensitive
	/// field too.
	/// </summary>
	[AvaloniaTest]
	public void IsHidden_Turns_The_Tooltip_Off([Values] bool isHidden, [Values] bool isSensitive)
	{
		// Arrange
		DatasetFieldView sut = new()
		{
			IsHidden = isHidden,
			IsSensitive = isSensitive,
			Text = RandomString.Create(16)
		};

		Window window = new()
		{
			Content = sut
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert (the plain text and the text of the link, which is not shown, each have the tooltip).
		bool[] isEnabled =
		[
			.. sut
				.GetLogicalDescendants()
				.OfType<TextBlock>()
				.SelectMany(static x => Interaction
					.GetBehaviors(x)
					.OfType<TextBlockAutoToolTipBehavior>())
				.Select(static x => x.IsEnabled)
		];

		isEnabled
			.Should()
			.HaveCount(2)
			.And
			.OnlyContain(x => x == !isHidden);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsSensitive" />: a sensitive field gives UI Automation the text it shows, a plain text or
	/// a link.
	/// </summary>
	[AvaloniaTest]
	public void IsSensitive_Gives_The_Shown_Text_To_The_Elements_Inside([Values] bool isHyperlink)
	{
		// Arrange
		string text = isHyperlink
			? $"https://example.com/{RandomString.Create(16)}"
			: RandomString.Create(16);

		DatasetFieldView sut = new()
		{
			IsSensitive = true,
			Text = text
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		string?[] names =
		[
			.. sut
				.GetVisualDescendants()
				.OfType<TextBlock>()
				.Where(static x => x.IsEffectivelyVisible)
				.Select(static x => ControlAutomationPeer
					.CreatePeerForElement(x)
					.GetName())
		];

		// Assert
		names
			.Should()
			.Contain(text);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsWithheld" />: a hidden value that stays out of the field shows its mask, named by the
	/// words of a hidden one, and gives nothing to copy.
	/// </summary>
	[AvaloniaTest]
	public void IsWithheld_Shows_The_Mask_Without_A_Value()
	{
		// Arrange
		DatasetFieldView sut = new() { IsWithheld = true };

		DatasetFieldView hidden = new()
		{
			IsHidden = true,
			Text = RandomString.Create(16)
		};

		// Act
		HeadlessWindow.Show(new StackPanel { Children = { sut, hidden } });

		// Assert
		sut.DisplayText
			.Should()
			.Be(SecretMask.Text);

		ControlAutomationPeer.CreatePeerForElement(sut).GetName()
			.Should()
			.Be(ControlAutomationPeer.CreatePeerForElement(hidden).GetName());

		sut.CopyToClipboardCommand.CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetFieldView.IsWithheldLink" />: the mask of a link is a link too, whose click hands the record of the
	/// field over.
	/// </summary>
	[AvaloniaTest]
	public void IsWithheldLink_Shows_The_Mask_As_A_Link([Values] bool isLink)
	{
		// Arrange
		object record = new();

		List<object?> opened = [];

		DatasetFieldView sut = new()
		{
			DataContext = record,
			IsWithheld = true,
			IsWithheldLink = isLink,
			OpenWithheldLinkCommand = new RelayCommand<object?>(opened.Add)
		};

		HeadlessWindow.Show(sut);

		NamedTextBlock mask = sut
			.GetVisualDescendants()
			.OfType<NamedTextBlock>()
			.Single(static x => x.IsEffectivelyVisible);

		HyperlinkButton link = sut
			.GetVisualDescendants()
			.OfType<HyperlinkButton>()
			.Single();

		// Act
		if (link.IsEffectivelyVisible)
		{
			((IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(link)).Invoke();
		}

		// Assert
		mask.Text
			.Should()
			.Be(SecretMask.Text);

		opened
			.Should()
			.Equal(isLink ? [record] : []);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.LinkAddress" />: the link of the field leads to its text, under the mask too, and a text
	/// that is no link gives no address.
	/// </summary>
	[AvaloniaTest]
	public void LinkAddress_Leads_Only_To_A_Link([Values] bool isHidden, [Values] bool isLink)
	{
		// Arrange
		Uri address = new(isLink ? "https://example.com/page" : "ftp://example.com/page");

		DatasetFieldView sut = new()
		{
			IsHidden = isHidden,
			Text = address.OriginalString
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut
			.GetVisualDescendants()
			.OfType<HyperlinkButton>()
			.Single()
			.NavigateUri
			.Should()
			.Be(isLink ? address : null);
	}

	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: the matches of a query set on the field are highlighted in its
	/// text, a plain one or a link.
	/// </summary>
	[AvaloniaTest]
	public void MatchHighlight_Reaches_The_Text_Of_The_Field([Values] bool isHyperlink)
	{
		// Arrange
		DatasetFieldView sut = new() { Text = isHyperlink ? "https://example.com/needle" : "a needle" };

		MatchHighlightBehavior.SetQuery(sut, TextQueryFactory.CreateTextQuery());

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Where(static x => x.IsEffectivelyVisible)
			.SelectMany(static x => x.Inlines ?? [])
			.OfType<Run>()
			.Where(static x => x.Background == TextHighlight.Brush)
			.Select(static x => x.Text)
			.Should()
			.Equal("needle");
	}

	/// <summary>
	/// <see cref="DatasetFieldView.Note" />: a field without a note builds no note view.
	/// </summary>
	[AvaloniaTest]
	public void Note_Absent_Builds_No_Note_View()
	{
		// Arrange
		DatasetFieldView sut = new()
		{
			Text = RandomString.Create(16)
		};

		Window window = new()
		{
			Content = sut
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetVisualDescendants().OfType<NoteView>()
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DatasetFieldView.Note" />: a note set on a shown field builds the note view that holds it.
	/// </summary>
	[AvaloniaTest]
	public void Note_Set_Later_Builds_The_Note_View_With_It()
	{
		// Arrange
		string note = RandomString.Create(16);

		DatasetFieldView sut = new()
		{
			Text = RandomString.Create(16)
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Note = note;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetVisualDescendants().OfType<NoteView>()
			.Should()
			.ContainSingle()
			.Which
			.Note
			.Should()
			.Be(note);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.ObjectId" />: the identifier of the dataset reaches the note view.
	/// </summary>
	[AvaloniaTest]
	public void ObjectId_Reaches_The_Note_View()
	{
		// Arrange
		Guid objectId = Guid.NewGuid();

		DatasetFieldView sut = new()
		{
			Note = RandomString.Create(16),
			ObjectId = objectId
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetVisualDescendants().OfType<NoteView>()
			.Should()
			.ContainSingle()
			.Which
			.ObjectId
			.Should()
			.Be(objectId);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.Text" />: a value that is no address, a hidden one too, stays out of the log of Avalonia,
	/// which tells of a failed binding with the value it could not convert.
	/// </summary>
	[AvaloniaTest]
	public void Text_Stays_Out_Of_The_Log_Of_Avalonia([Values] bool isHidden)
	{
		// Arrange (the slash in the password cuts the host off, so the text cannot be read as an address).
		const string value = "postgres://admin:pa/ss@host:5432/db";

		RecordingBindingLogSink log = new();

		ILogSink? previous = Logger.Sink;

		Logger.Sink = log;

		try
		{
			// Act
			HeadlessWindow.Show(new DatasetFieldView
			{
				IsHidden = isHidden,
				Text = value
			});
		}
		finally
		{
			Logger.Sink = previous;
		}

		// Assert
		log.Entries.Where(static x => x.Contains(value, StringComparison.Ordinal))
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="DatasetFieldView.ToggleWithheldCommand" />: the eye shows what came of the command and not of the click, so
	/// that a refused value stays hidden with its eye closed.
	/// </summary>
	[AvaloniaTest]
	public void ToggleWithheldCommand_Decides_The_State_Of_The_Eye([Values] bool isRefused)
	{
		// Arrange
		DatasetFieldView sut = new()
		{
			IsSecret = true,
			IsWithheld = true
		};

		sut.ToggleWithheldCommand = new RelayCommand(() => sut.IsWithheld = isRefused);

		Window window = HeadlessWindow.Show(sut);

		ToggleButton eye = sut
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.Single(static x => x.IsEffectivelyVisible);

		bool? wasChecked = eye.IsChecked;

		// Act
		window.Click(eye);

		// Assert
		wasChecked
			.Should()
			.BeTrue();

		eye.IsChecked
			.Should()
			.Be(isRefused);
	}
	#endregion
}
