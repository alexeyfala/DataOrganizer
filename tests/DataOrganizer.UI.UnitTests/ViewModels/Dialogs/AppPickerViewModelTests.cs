using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.UI.ViewModels.Dialogs;
using NSubstitute;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.Dialogs;

/// <summary>
/// Tests of <see cref="AppPickerViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class AppPickerViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="AppPickerViewModel.BrowseCommand" />: the file picker offers one file to choose among the executables.
	/// </summary>
	[Test]
	public async Task BrowseCommand_Offers_One_Executable()
	{
		// Arrange
		FileOpenParameters? parameters = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileSystemPicker picker = Substitute.For<IFileSystemPicker>();

			_ = picker.SelectFilesAsync(Arg.Do<FileOpenParameters>(x => parameters = x));

			builder.RegisterInstance(picker);
		});

		AppPickerViewModel sut = mock.Create<AppPickerViewModel>();

		// Act
		await sut
			.BrowseCommand
			.ExecuteAsync(null);

		// Assert
		parameters!.AllowMultiple
			.Should()
			.BeFalse();

		parameters.FileTypes.Select(static x => new { x.Name, Patterns = string.Join(", ", x.Patterns) })
			.Should()
			.Equal(new { Name = "Executable", Patterns = "*.exe" });
	}
	#endregion
}
