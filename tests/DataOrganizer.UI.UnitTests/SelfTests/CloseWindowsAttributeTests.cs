using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Attributes;
using DialogHostAvalonia;
using NSubstitute;
using NUnit.Framework.Interfaces;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.SelfTests;

/// <summary>
/// Tests of <see cref="CloseWindowsAttribute" /> type.
/// </summary>
[TestFixture]
internal sealed class CloseWindowsAttributeTests
{
	#region Methods
	/// <summary>
	/// <see cref="CloseWindowsAttribute.AfterTest" />: a window left open is closed.
	/// </summary>
	[AvaloniaTest]
	public void AfterTest_Closes_The_Window_Left_Open()
	{
		// Arrange
		Window window = HeadlessWindow.Show(new Border());

		CloseWindowsAttribute sut = new();

		// Act
		sut.AfterTest(Substitute.For<ITest>());

		// Assert
		window.IsVisible
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="CloseWindowsAttribute.AfterTest" />: runs after each test of the assembly, so that the next one meets no
	/// dialog host of a window left open.
	/// </summary>
	[AvaloniaTest]
	[Repeat(2)]
	public void AfterTest_Keeps_The_Window_From_The_Next_Test()
	{
		// Arrange
		const string identifier = nameof(CloseWindowsAttribute);

		DialogHost host = new()
		{
			Identifier = identifier
		};

		HeadlessWindow.Show(host);

		// Act
		// The second round is the next test.
		_ = DialogHost.Show(new TextBlock(), identifier);

		// Assert
		host.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="CloseWindowsAttribute.BeforeTest" />: the window of a failed test is left alone by a plain test, which runs
	/// on another thread, and closed by the next headless test.
	/// </summary>
	[AvaloniaTest]
	public async Task BeforeTest_Closes_The_Window_Of_A_Failed_Test()
	{
		// Arrange
		ITest test = Substitute.For<ITest>();

		Window window = HeadlessWindow.Show(new Border());

		CloseWindowsAttribute sut = new();

		// Act
		await Task.Run(() => sut.BeforeTest(test));

		bool isOpenAfterPlainTest = window.IsVisible;

		sut.BeforeTest(test);

		// Assert
		isOpenAfterPlainTest
			.Should()
			.BeTrue();

		window.IsVisible
			.Should()
			.BeFalse();
	}
	#endregion
}
