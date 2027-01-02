using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the behaviors of the application against a state that does not survive the return of their element.
/// </summary>
[Guard]
[TestFixture]
internal sealed class BehaviorFieldDisposalTests
{
	#region Methods
	/// <summary>
	/// A behavior is detached each time its element leaves the visual tree, and the same instance is attached again on the
	/// return, so it never disposes a read-only field: a composite disposable is cleared, a serial one is emptied, and any
	/// other disposable is created anew at each attach.
	/// </summary>
	[Test]
	public void Behaviors_Dispose_No_Read_Only_Field()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		INamedTypeSymbol behaviorInterface = compilation.GetTypeByMetadataName(typeof(IBehavior).FullName!)!;

		INamedTypeSymbol[] behaviors =
		[
			.. DeclaredTypeReader
				.FindTypes(compilation, RepositoryFiles.SourcePrefix)
				.Where(x => x.AllInterfaces.Contains(behaviorInterface, SymbolEqualityComparer.Default))
		];

		// Act
		string[] disposals =
		[
			.. behaviors
				.SelectMany(x => ReadOnlyFieldDisposalReader.FindDisposals(compilation, x))
				.Select(static x => SymbolDescription.Describe(x.GetLocation(), $"{x}"))
		];

		// Assert
		behaviors
			.Should()
			.NotBeEmpty();

		disposals
			.Should()
			.HaveCount(0);
	}
	#endregion
}
