using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.Views;
using Material.Icons;
using Material.Icons.Avalonia;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="IconsBlock" /> type.
/// </summary>
[TestFixture]
internal sealed class IconsBlockTests
{
	#region Methods
	/// <summary>
	/// <see cref="IconsBlock.EncryptionStatus" />: the lock shows to UI Automation as an image named by its tip, so the
	/// encryption of an object can be read without a picture of the screen.
	/// </summary>
	[AvaloniaTest]
	public void EncryptionStatus_Shows_As_An_Image_Named_By_Its_Tip([Values(EncryptionStatus.Decrypted, EncryptionStatus.Encrypted)] EncryptionStatus status)
	{
		// Arrange
		IconsBlock sut = new()
		{
			EncryptionStatus = status
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		MaterialIcon icon = sut
			.GetVisualDescendants()
			.OfType<MaterialIcon>()
			.Single(static x => x.IsEffectivelyVisible);

		// Act
		AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(icon);

		// Assert
		peer.GetAutomationControlType()
			.Should()
			.Be(AutomationControlType.Image);

		peer.GetName()
			.Should()
			.NotBeNullOrEmpty()
			.And
			.Be((string?)ToolTip.GetTip(icon));
	}

	/// <summary>
	/// <see cref="IconsBlock.HasNote" />: the block of an object without a note builds no note view.
	/// </summary>
	[AvaloniaTest]
	public void HasNote_Off_Builds_No_Note_View()
	{
		// Arrange
		IconsBlock sut = new();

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
	/// <see cref="IconsBlock.HasNote" />: a note that an object gets while its block is shown builds the visible note view.
	/// </summary>
	[AvaloniaTest]
	public void HasNote_Set_Later_Builds_The_Note_View()
	{
		// Arrange
		IconsBlock sut = new();

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.HasNote = true;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetVisualDescendants().OfType<NoteView>()
			.Should()
			.ContainSingle()
			.Which
			.IsEffectivelyVisible
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="IconsBlock.HotkeysToolTip" />: the keyboard icon keeps its tip while the block is out of the tree.
	/// </summary>
	[AvaloniaTest]
	public void HotkeysToolTip_Stays_On_The_Icon_While_The_Block_Is_Out_Of_The_Tree()
	{
		// Arrange
		const string toolTip = "Ctrl+1";

		IconsBlock sut = new()
		{
			HotkeysToolTip = toolTip
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		MaterialIcon keyboard = sut
			.GetVisualDescendants()
			.OfType<MaterialIcon>()
			.Single(static x => x.Kind == MaterialIconKind.KeyboardVariant);

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		ToolTip.GetTip(keyboard)
			.Should()
			.Be(toolTip);
	}

	/// <summary>
	/// <see cref="IconsBlock.NoteItem" />: the note view gets the identifier of the object.
	/// </summary>
	[AvaloniaTest]
	public void NoteItem_Gives_Its_Identifier_To_The_Note_View()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		IconsBlock sut = new()
		{
			HasNote = true,
			NoteItem = folder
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
			.Be(folder.Id);
	}
	#endregion
}
