using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the application against subscriptions to events made by hand.
/// </summary>
[Guard]
[TestFixture]
internal sealed class EventSubscriptionTests
{
	#region Methods
	/// <summary>
	/// The application follows an event through an observable, whose subscription ends with its disposable:
	/// <c>+=</c> and <c>-=</c> on an event stand only in the lambdas of the operators that make the observable.
	/// </summary>
	[Test]
	public void Events_Are_Followed_Through_Observables()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		// Act
		AssignmentExpressionSyntax[] subscriptions =
		[
			.. EventSubscriptionReader.FindSubscriptions(compilation, RepositoryFiles.SourcePrefix)
		];

		string[] handMade =
		[
			.. subscriptions
				.Where(x => !EventSubscriptionReader.IsMadeByObservable(compilation, x))
				.Select(static x => SymbolDescription.Describe(x.GetLocation(), $"{x.Left} {x.OperatorToken}"))
		];

		// Assert
		subscriptions
			.Should()
			.NotBeEmpty();

		handMade
			.Should()
			.HaveCount(0);
	}
	#endregion
}
