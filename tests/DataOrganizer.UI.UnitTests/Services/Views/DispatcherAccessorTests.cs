using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.UI.Services.Views;
using NSubstitute;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Services.Views;

/// <summary>
/// Tests of <see cref="DispatcherAccessor" /> type.
/// </summary>
[TestFixture]
internal sealed class DispatcherAccessorTests
{
	#region Methods
	/// <summary>
	/// <see cref="DispatcherAccessor.Post" />: the action goes to the Avalonia dispatcher at the matching priority.
	/// </summary>
	[TestCaseSource(nameof(Priorities))]
	public void Post_Posts_At_The_Matching_Avalonia_Priority(UiPriority priority, DispatcherPriority expected)
	{
		// Arrange
		IDispatcher dispatcher = Substitute.For<IDispatcher>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(dispatcher));

		DispatcherAccessor sut = mock.Create<DispatcherAccessor>();

		static void DoNothing()
		{
		}

		// Act
		sut.Post(DoNothing, priority);

		// Assert
		dispatcher
			.Received(1)
			.Post(DoNothing, expected);
	}

	/// <summary>
	/// <see cref="DispatcherAccessor.PostAsync(Func{Task}, UiPriority)" />: a lambda that returns a task, posted through
	/// the interface, gives a task that ends with that task and carries its failure.
	/// </summary>
	[Test]
	public async Task PostAsync_Ends_With_The_Posted_Task_And_Its_Failure()
	{
		// Arrange
		TaskCompletionSource work = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDispatcher dispatcher = Substitute.For<IDispatcher>();

			dispatcher
				.When(x => x.Post(Arg.Any<Action>(), Arg.Any<DispatcherPriority>()))
				.Do(x => x.Arg<Action>().Invoke());

			builder.RegisterInstance(dispatcher);

			// Resolved by its interface, as the services that post work see it.
			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		IDispatcherAccessor sut = mock.Create<IDispatcherAccessor>();

		// Act
		Task posted = sut.PostAsync(() => work.Task);

		bool isEndedBeforeTheWork = posted.IsCompleted;

		work.SetException(new InvalidOperationException());

		// Assert
		isEndedBeforeTheWork
			.Should()
			.BeFalse();

		await FluentActions.Awaiting(() => posted)
			.Should()
			.ThrowAsync<InvalidOperationException>();
	}

	/// <summary>
	/// <see cref="DispatcherAccessor.PostAsync(Action, UiPriority)" />: the work goes to the Avalonia dispatcher at the
	/// matching priority.
	/// </summary>
	[TestCaseSource(nameof(Priorities))]
	public void PostAsync_Posts_At_The_Matching_Avalonia_Priority(UiPriority priority, DispatcherPriority expected)
	{
		// Arrange
		IDispatcher dispatcher = Substitute.For<IDispatcher>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(dispatcher));

		DispatcherAccessor sut = mock.Create<DispatcherAccessor>();

		// Act
		_ = sut.PostAsync(static () => { }, priority);

		// Assert
		dispatcher
			.Received(1)
			.Post(Arg.Any<Action>(), expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Each priority of the application with the Avalonia priority it stands for.
	/// </summary>
	private static TestCaseData[] Priorities() =>
	[
		new(UiPriority.Default, default(DispatcherPriority)),
		new(UiPriority.Background, DispatcherPriority.Background)
	];
	#endregion
}
