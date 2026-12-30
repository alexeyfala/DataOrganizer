using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.Workflows.AppLifecycle.Services;

namespace DataOrganizer.UI.UnitTests.ViewModels;

/// <summary>
/// Tests of <see cref="EditingFilesViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class EditingFilesViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTab" />: hands the focus on, after a tab closed from outside did not.
	/// </summary>
	[Test]
	public void CloseTab_Hands_The_Focus_On()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 2)];

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		files.ForEach(sut.OpenInEditor);

		sut.CloseTabFromOutside(files[0]);

		// Act
		sut.CloseTab(files[1]);

		// Assert
		sut.HandsFocusOn
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTab" />: removes the tab from the control and clears the file's editing flag.
	/// </summary>
	[Test]
	public void CloseTab_Removes_Tab_From_TabControl()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto.IsEditing = true;

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		// Act
		sut.CloseTab(dto);

		// Assert
		sut.Items
			.Should()
			.NotContain(dto);

		dto.IsEditing
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.CloseTabFromOutside" />: removes the tab, clears the file's editing flag and does
	/// not hand the focus on.
	/// </summary>
	[Test]
	public void CloseTabFromOutside_Removes_The_Tab_Without_Handing_The_Focus_On()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		sut.OpenInEditor(dto);

		// Act
		sut.CloseTabFromOutside(dto);

		// Assert
		sut.Items
			.Should()
			.BeEmpty();

		dto.IsEditing
			.Should()
			.BeFalse();

		sut.HandsFocusOn
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.OpenInEditor" />: a file already being edited is not added again.
	/// </summary>
	[Test]
	public void OpenInEditor_Cannot_Open_File_Twice()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto.IsEditing = true;

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		// Act
		sut.OpenInEditor(dto);

		// Assert
		sut.Items
			.Should()
			.NotContain(dto);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.OpenInEditor" />: adds the file as a tab, sets its editing flag and selects it.
	/// </summary>
	[Test]
	public void OpenInEditor_Opens_File_In_Built_In_Editor()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		// Act
		sut.OpenInEditor(dto);

		// Assert
		dto.IsEditing
			.Should()
			.BeTrue();

		sut.Items
			.Should()
			.Contain(dto);

		sut.SelectedIndex
			.Should()
			.Be(sut.Items.Count - 1);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.OpenInEditor" />: a file open already gets its tab selected.
	/// </summary>
	[Test]
	public void OpenInEditor_Selects_The_Tab_Of_An_Open_File()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3)];

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		files.ForEach(sut.OpenInEditor);

		// Act
		sut.OpenInEditor(files[1]);

		// Assert
		sut.Items
			.Should()
			.Equal(files);

		sut.SelectedIndex
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.RestoreTabsCommand" />: without tabs in the work session the editor opens none.
	/// </summary>
	[Test]
	public void RestoreTabsCommand_Opens_Nothing_Without_Tabs_In_The_Session()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<WorkSession>()
			.AsImplementedInterfaces()
			.SingleInstance());

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		// Act
		sut
			.RestoreTabsCommand
			.Execute(null);

		// Assert
		sut.Items
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.RestoreTabsCommand" />: the files the work session keeps open in their order, with
	/// the tab of the selected file selected and the previous file kept for Ctrl+Tab.
	/// </summary>
	[Test]
	public void RestoreTabsCommand_Opens_The_Tabs_Of_The_Session()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3)];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				EditorTabs = new()
				{
					Files = files,
					PreviousFile = files[2],
					SelectedFile = files[1]
				}
			};

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		// Act
		sut
			.RestoreTabsCommand
			.Execute(null);

		// Assert
		sut.Items
			.Should()
			.Equal(files);

		sut.SelectedIndex
			.Should()
			.Be(1);

		sut.PreviousFile
			.Should()
			.BeSameAs(files[2]);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.RestoreTabsCommand" />: the first tab is selected when the tab of the selected file
	/// has been dropped meanwhile.
	/// </summary>
	[Test]
	public void RestoreTabsCommand_Selects_The_First_Tab_Without_The_Selected_File()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			WorkSession session = new()
			{
				EditorTabs = new()
				{
					Files = [.. ItemDtoFactory.CreateFileDtos(count: 2)],
					PreviousFile = null,
					SelectedFile = ItemDtoFactory.CreateFileDto()
				}
			};

			builder
				.RegisterInstance(session)
				.AsImplementedInterfaces();
		});

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		// Act
		sut
			.RestoreTabsCommand
			.Execute(null);

		// Assert
		sut.SelectedIndex
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.State" />: the file of a closed tab is no way back for Ctrl+Tab.
	/// </summary>
	[Test]
	public void State_Drops_A_Closed_Previous_File()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 2)];

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		sut
			.Items
			.AddRange(files);

		sut.PreviousFile = files[1];

		sut.CloseTab(files[1]);

		// Act
		EditorTabsState state = sut.State;

		// Assert
		state.PreviousFile
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="EditingFilesViewModel.State" />: the files of the tabs in their order, with the selected one and the
	/// previous one.
	/// </summary>
	[Test]
	public void State_Holds_The_Tabs()
	{
		// Arrange
		FileDto[] files = [.. ItemDtoFactory.CreateFileDtos(count: 3)];

		using AutoMock mock = AutoMock.GetLoose();

		EditingFilesViewModel sut = mock.Create<EditingFilesViewModel>();

		sut
			.Items
			.AddRange(files);

		sut.SelectedIndex = 1;

		sut.PreviousFile = files[0];

		// Act
		EditorTabsState state = sut.State;

		// Assert
		state.Files
			.Should()
			.Equal(files);

		state.SelectedFile
			.Should()
			.BeSameAs(files[1]);

		state.PreviousFile
			.Should()
			.BeSameAs(files[0]);
	}
	#endregion
}
