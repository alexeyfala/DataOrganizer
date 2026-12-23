using AwesomeAssertions;
using DataOrganizer.UI.ViewModels;
using System;

namespace DataOrganizer.UI.UnitTests.ViewModels;

/// <summary>
/// Tests of <see cref="ObservableDisposableBase" /> type.
/// </summary>
[TestFixture]
internal sealed class ObservableDisposableBaseTests
{
	#region Methods
	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the first call invokes AfterDispose once and marks the instance disposed.
	/// </summary>
	[Test]
	public void Dispose_Calls_AfterDispose_Once_On_First_Call()
	{
		// Arrange
		Sut sut = new();

		// Act
		sut.Dispose();

		// Assert
		sut.AfterDisposeCallCount
			.Should()
			.Be(1);

		sut.IsDisposed
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: repeated calls do not throw and invoke AfterDispose only once.
	/// </summary>
	[Test]
	public void Dispose_Is_Idempotent()
	{
		// Arrange
		using Sut sut = new();

		// Act
		Action act = () =>
		{
			sut.Dispose();

			sut.Dispose();

			sut.Dispose();
		};

		// Assert
		act
			.Should()
			.NotThrow();

		sut.AfterDisposeCallCount
			.Should()
			.Be(1);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Minimal concrete subclass used to exercise the abstract base.
	/// </summary>
	private sealed class Sut : ObservableDisposableBase
	{
		#region Properties
		/// <summary>
		/// Number of times <see cref="AfterDispose" /> was invoked.
		/// </summary>
		public int AfterDisposeCallCount { get; private set; }
		#endregion

		#region Methods
		/// <inheritdoc />
		protected override void AfterDispose()
		{
			base.AfterDispose();

			AfterDisposeCallCount++;
		}
		#endregion
	}
	#endregion
}
