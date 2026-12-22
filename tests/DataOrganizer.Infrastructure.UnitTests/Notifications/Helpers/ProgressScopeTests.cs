using Autofac;
using Autofac.Core.Activators.Reflection;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Notifications.Helpers;
using DataOrganizer.Infrastructure.Notifications.Messages;
using System.Collections.Generic;
using System.Reflection;

namespace DataOrganizer.Infrastructure.UnitTests.Notifications.Helpers;

/// <summary>
/// Tests of <see cref="ProgressScope" /> type.
/// </summary>
[TestFixture]
internal sealed class ProgressScopeTests
{
	#region Data
	/// <summary>
	/// Constructor finder that also sees the internal constructor of the subject.
	/// </summary>
	private static readonly DefaultConstructorFinder AllConstructors = new(static type => type.GetConstructors(
		BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public));
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ProgressScope.Dispose" />: the first disposal hides the progress bar.
	/// </summary>
	[Test]
	public void Dispose_Hides_The_Progress_Bar_At_The_First_Call()
	{
		// Arrange
		List<bool> visibility = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// Holds its recipients strongly, so the recipient made here lives through the test.
			IMessenger messenger = new StrongReferenceMessenger();

			messenger.Register<ShowProgressBarMessage>(new object(), (_, message) => visibility.Add(message.IsVisible));

			builder.RegisterInstance(messenger);

			builder
				.RegisterType<ProgressScope>()
				.FindConstructorsWith(AllConstructors)
				.ExternallyOwned();
		});

		ProgressScope sut = mock.Create<ProgressScope>();

		// Act
		sut.Dispose();

		// Assert
		visibility
			.Should()
			.Equal(false);
	}

	/// <summary>
	/// <see cref="ProgressScope.Dispose" />: the progress bar is hidden once, however many times the scope is disposed.
	/// </summary>
	[Test]
	public void Dispose_Hides_The_Progress_Bar_Once()
	{
		// Arrange
		List<bool> visibility = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// Holds its recipients strongly, so the recipient made here lives through the test.
			IMessenger messenger = new StrongReferenceMessenger();

			messenger.Register<ShowProgressBarMessage>(new object(), (_, message) => visibility.Add(message.IsVisible));

			builder.RegisterInstance(messenger);

			builder
				.RegisterType<ProgressScope>()
				.FindConstructorsWith(AllConstructors)
				.ExternallyOwned();
		});

		ProgressScope sut = mock.Create<ProgressScope>();

		// Act
		sut.Dispose();

		sut.Dispose();

		// Assert
		visibility
			.Should()
			.Equal(false);
	}
	#endregion
}
