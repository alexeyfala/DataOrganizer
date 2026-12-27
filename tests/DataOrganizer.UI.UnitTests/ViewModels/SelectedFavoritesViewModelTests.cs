using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Favorites.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels;

/// <summary>
/// Tests of <see cref="SelectedFavoritesViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class SelectedFavoritesViewModelTests
{
	#region Data
	/// <summary>
	/// Pause after which a typed search takes effect.
	/// </summary>
	private static readonly TimeSpan SearchPause = TimeSpan.FromMilliseconds(500);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SelectedFavoritesViewModel.CategorySearch" />: the category chosen last comes back once the search shows it
	/// again while nothing is chosen.
	/// </summary>
	[Test]
	public void CategorySearch_Brings_Back_The_Category_Chosen_Last()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			// The choice of the category and of the favorite is posted to the UI thread.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		// Without a context the filter applies the search on this thread, as the pause ends.
		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		List<FavoriteCategory> categories = [.. FavoriteFactory.CreateFavoriteCategories(3)];

		FavoriteCategory chosen = categories[0];

		sut.Initialize(
			navigationColumnWidth: 100.0,
			selectedCategoryId: chosen.Id,
			categories: categories,
			orderedCategoryIds: [],
			selectedPairs: []);

		// The search hides the chosen category after its pause, and the list lets the choice go.
		sut.CategorySearch = Guid
			.NewGuid()
			.ToString();

		time.Advance(SearchPause);

		sut.SelectedCategory = null;

		// Act
		sut.CategorySearch = null;

		time.Advance(SearchPause);

		// Assert
		sut.SelectedCategory
			.Should()
			.BeSameAs(chosen);
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: a copy that ends after the list is disposed, as when the
	/// popup closes meanwhile, does not fail.
	/// </summary>
	[Test]
	public async Task CopyContentCommand_Does_Not_Fail_When_The_Copy_Ends_After_Dispose()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		List<Task> scheduled = [];

		TaskCompletionSource<bool> copied = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IContentCopier contentCopier = Substitute.For<IContentCopier>();

			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			contentCopier
				.CopyAsync(file, Arg.Any<bool>())
				.Returns(copied.Task);

			exceptionHandler.Watch(Arg.Do<Task>(scheduled.Add));

			builder.RegisterInstance(contentCopier);

			builder.RegisterInstance(exceptionHandler);
		});

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		sut
			.CopyContentCommand
			.Execute(file);

		sut.Dispose();

		// Act
		copied.SetResult(true);

		// Assert
		Func<Task> copy = () => scheduled.Single();

		await copy
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: a file copied from the list goes into the copy history,
	/// and a shown list moves it at its next showing.
	/// </summary>
	[Test]
	public void CopyContentCommand_Puts_The_File_Into_The_Copy_History()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		ICopyHistoryRecorder copyHistory = Substitute.For<ICopyHistoryRecorder>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			IFileTextCopier fileTextCopier = Substitute.For<IFileTextCopier>();

			dbAccess
				.ExistsAsync(file.Id)
				.Returns(true);

			fileTextCopier
				.CopyAsync(file, Arg.Any<string>())
				.Returns(FileTextStatus.Text);

			builder.RegisterInstance(copyHistory);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(fileTextCopier);

			builder
				.RegisterType<ContentCopier>()
				.As<IContentCopier>();
		});

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		// Act
		sut
			.CopyContentCommand
			.Execute(file);

		// Assert
		copyHistory
			.Received(1)
			.Add(file, false);
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.CopyContentCommand" />: the copied file becomes the selected favorite.
	/// </summary>
	[Test]
	public void CopyContentCommand_Selects_The_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		using AutoMock mock = AutoMock.GetLoose();

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		// Act
		sut
			.CopyContentCommand
			.Execute(file);

		// Assert
		sut.SelectedFavorite
			.Should()
			.BeSameAs(file);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: it clears all collections and selection properties.
	/// </summary>
	[Test]
	public void Dispose_Clears_Properties()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The choice of the category and of the favorite is posted to the UI thread.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		const int count = 5;

		List<FavoriteCategory> categories = [.. FavoriteFactory.CreateFavoriteCategories(count)];

		Guid selectedCategoryId = categories[0].Id;

		// The favorites of the selected category are what fills the favorites collection.
		categories[0]
			.Children
			.AddRange(ItemDtoFactory.CreateFileDtos(count));

		sut.Initialize(
			navigationColumnWidth: RandomValues.CreateDouble(100.0, 300.0),
			selectedCategoryId: selectedCategoryId,
			categories: categories,
			orderedCategoryIds: [.. categories.Select(x => x.Id)],
			selectedPairs: [.. FavoriteFactory.CreateFavoriteSelections(count)]);

		sut.Favorites
			.Should()
			.NotBeEmpty();

		// Act
		sut.Dispose();

		// Assert
		sut.Categories
			.Should()
			.BeEmpty();

		sut.Favorites
			.Should()
			.BeEmpty();

		sut.OrderedCategoryIds
			.Should()
			.BeEmpty();

		sut.SelectedPairs
			.Should()
			.BeEmpty();

		sut.SelectedCategory
			.Should()
			.BeNull();

		sut.SelectedFavorite
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="SelectedFavoritesViewModel.FavoriteSearch" />: the favorite chosen last comes back once the search shows it
	/// again while nothing is chosen.
	/// </summary>
	[Test]
	public void FavoriteSearch_Brings_Back_The_Favorite_Chosen_Last()
	{
		// Arrange
		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance<TimeProvider>(time);

			// The choice of the category and of the favorite is posted to the UI thread.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		// Without a context the filter applies the search on this thread, as the pause ends.
		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		FavoriteCategory category = FavoriteFactory.CreateFavoriteCategory();

		category
			.Children
			.AddRange(ItemDtoFactory.CreateFileDtos(3));

		FileDto chosen = category.Children[0];

		sut.Initialize(
			navigationColumnWidth: 100.0,
			selectedCategoryId: category.Id,
			categories: [category],
			orderedCategoryIds: [],
			selectedPairs: []);

		sut.SelectedFavorite = chosen;

		// The search hides the chosen favorite after its pause, and the list lets the choice go.
		sut.FavoriteSearch = Guid
			.NewGuid()
			.ToString();

		time.Advance(SearchPause);

		sut.SelectedFavorite = null;

		// Act
		sut.FavoriteSearch = null;

		time.Advance(SearchPause);

		// Assert
		sut.SelectedFavorite
			.Should()
			.BeSameAs(chosen);
	}

	/// <summary>
	/// <see cref="SelectedFavoritesViewModel.Initialize" />: an id that the stored order repeats, as a file edited by hand
	/// may do, keeps only its first place.
	/// </summary>
	[Test]
	public void Initialize_Drops_A_Repeated_Id_Of_A_Category()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		List<FavoriteCategory> categories = [.. FavoriteFactory.CreateFavoriteCategories(2)];

		// Act
		sut.Initialize(
			navigationColumnWidth: RandomValues.CreateDouble(100.0, 300.0),
			selectedCategoryId: categories[0].Id,
			categories: categories,
			orderedCategoryIds: [categories[1].Id, categories[0].Id, categories[1].Id],
			selectedPairs: []);

		// Assert
		sut.OrderedCategoryIds
			.Should()
			.Equal(categories[1].Id, categories[0].Id);
	}

	/// <summary>
	/// <see cref="SelectedFavoritesViewModel.Initialize" />: the stored order drops the ids of the categories that are gone,
	/// also when two of them stand in a row.
	/// </summary>
	[Test]
	public void Initialize_Drops_The_Ids_Of_Categories_That_Are_Gone()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		List<FavoriteCategory> categories = [.. FavoriteFactory.CreateFavoriteCategories(2)];

		// Act
		sut.Initialize(
			navigationColumnWidth: RandomValues.CreateDouble(100.0, 300.0),
			selectedCategoryId: categories[0].Id,
			categories: categories,
			orderedCategoryIds: [categories[1].Id, Guid.NewGuid(), Guid.NewGuid(), categories[0].Id],
			selectedPairs: []);

		// Assert
		sut.OrderedCategoryIds
			.Should()
			.Equal(categories[1].Id, categories[0].Id);
	}

	/// <summary>
	/// <see cref="SelectedFavoritesViewModel.Initialize" />: it populates the collections and selection properties from the supplied data.
	/// </summary>
	[Test]
	public void Initialize_Initializes_Properties()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The choice of the category and of the favorite is posted to the UI thread.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		const int count = 5;

		List<FavoriteCategory> categories = [.. FavoriteFactory.CreateFavoriteCategories(count)];

		// Act
		sut.Initialize(
			navigationColumnWidth: RandomValues.CreateDouble(100.0, 300.0),
			selectedCategoryId: categories[0].Id,
			categories: categories,
			orderedCategoryIds: [.. categories.OrderBy(x => x.Name).Select(x => x.Id)],
			selectedPairs: [.. FavoriteFactory.CreateFavoriteSelections(count)]);

		// Assert
		sut.NavigationColumnWidth
			.Should()
			.NotBe(default);

		sut.SelectedCategory
			.Should()
			.NotBeNull();

		sut.Categories
			.Should()
			.NotBeEmpty();

		sut.OrderedCategoryIds
			.Should()
			.NotBeEmpty();

		sut.SelectedPairs
			.Should()
			.NotBeEmpty();
	}

	/// <summary>
	/// <see cref="FileListViewModelBase.ShowInEditorCommand" />: the object is shown in the editor, whichever main window shows.
	/// </summary>
	[Test]
	public void ShowInEditorCommand_Shows_The_Object_In_The_Editor()
	{
		// Arrange
		Guid id = Guid.NewGuid();

		List<Guid> shown = [];

		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<ShowInEditorMessage>(this, (_, message) => shown.Add(message.Id));

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(messenger));

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		// Act
		sut
			.ShowInEditorCommand
			.Execute(id);

		// Assert
		shown
			.Should()
			.Equal(id);
	}

	/// <summary>
	/// <see cref="SelectedFavoritesViewModel.SizeChangedCommand" />: the navigation column narrows below the view width
	/// when the view shrinks.
	/// </summary>
	[Test]
	public void SizeChangedCommand_Clamps_The_Navigation_Column_To_Less_Than_The_View_Width()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		SynchronizationContext.SetSynchronizationContext(null);

		SelectedFavoritesViewModel sut = mock.Create<SelectedFavoritesViewModel>();

		const double viewWidth = 250.0;

		sut.NavigationColumnWidth = viewWidth * 2;

		// Act
		sut
			.SizeChangedCommand
			.Execute(viewWidth);

		// Assert
		sut.NavigationColumnWidth
			.Should()
			.BeLessThan(viewWidth);
	}
	#endregion
}
