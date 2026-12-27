using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.TestSupport.Common;
using NSubstitute;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.FileExecution.Services;

/// <summary>
/// Tests of <see cref="WindowsAppResolver" /> type.
/// </summary>
[TestFixture]
internal sealed class WindowsAppResolverTests
{
	#region Data
	/// <summary>
	/// Path of the application the user picks to open the file.
	/// </summary>
	private const string PickedAppPath = @"C:\Apps\picked.exe";

	/// <summary>
	/// Path of the file to open.
	/// </summary>
	private static readonly string FilePath = TestPath.Combine("Sandbox", "notes.txt");
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="WindowsAppResolver.ResolveAsync" />: a file with an associated program is left to the system, and the
	/// user is not asked.
	/// </summary>
	[Test]
	public async Task ResolveAsync_Leaves_A_File_With_An_Associated_Program_To_The_System()
	{
		// Arrange
		IAppPicker appPicker = Substitute.For<IAppPicker>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileAssociationService fileAssociation = Substitute.For<IFileAssociationService>();

			fileAssociation
				.HasAssociatedApp(".txt")
				.Returns(true);

			builder.RegisterInstance(appPicker);

			builder.RegisterInstance(fileAssociation);
		});

		WindowsAppResolver sut = mock.Create<WindowsAppResolver>();

		// Act
		AppResolution result = await sut.ResolveAsync(FilePath, isSensitive: false);

		// Assert
		result
			.Should()
			.Be(new SystemAppResolution());

		await appPicker
			.DidNotReceive()
			.PickAppAsync(Arg.Any<string>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="WindowsAppResolver.ResolveAsync" />: the user who closes the picker without a program cancels the
	/// opening.
	/// </summary>
	[Test]
	public async Task ResolveAsync_Reports_A_Cancelled_Choice()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppPicker appPicker = Substitute.For<IAppPicker>();

			IFileAssociationService fileAssociation = Substitute.For<IFileAssociationService>();

			// The user closes the picker without a program.
			appPicker
				.PickAppAsync(FilePath, Arg.Any<bool>())
				.Returns((AssociatedAppInfo?)null);

			// No program is associated with the extension.
			fileAssociation
				.HasAssociatedApp(".txt")
				.Returns(false);

			builder.RegisterInstance(appPicker);

			builder.RegisterInstance(fileAssociation);
		});

		WindowsAppResolver sut = mock.Create<WindowsAppResolver>();

		// Act
		AppResolution result = await sut.ResolveAsync(FilePath, isSensitive: false);

		// Assert
		result
			.Should()
			.Be(new CancelledAppResolution());
	}

	/// <summary>
	/// <see cref="WindowsAppResolver.ResolveAsync" />: without an associated program the program the user picks opens the
	/// file, and the picker learns whether the file is sensitive.
	/// </summary>
	[Test]
	public async Task ResolveAsync_Returns_The_Picked_Program_Without_An_Associated_Program([Values] bool isSensitive)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppPicker appPicker = Substitute.For<IAppPicker>();

			IFileAssociationService fileAssociation = Substitute.For<IFileAssociationService>();

			appPicker
				.PickAppAsync(FilePath, isSensitive)
				.Returns(new AssociatedAppInfo
				{
					AppName = "Picked",
					AppPath = PickedAppPath
				});

			fileAssociation
				.HasAssociatedApp(".txt")
				.Returns(false);

			builder.RegisterInstance(appPicker);

			builder.RegisterInstance(fileAssociation);
		});

		WindowsAppResolver sut = mock.Create<WindowsAppResolver>();

		// Act
		AppResolution result = await sut.ResolveAsync(FilePath, isSensitive);

		// Assert
		result
			.Should()
			.Be(new ChosenAppResolution(PickedAppPath));
	}
	#endregion
}
