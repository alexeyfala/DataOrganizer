using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using System;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="CompilationFactory" /> type.
/// </summary>
[TestFixture]
internal sealed class CompilationFactoryTests
{
	#region Methods
	/// <summary>
	/// <see cref="CompilationFactory.CreateCompilation" />: a sample whose errors are all marked, with their codes and
	/// places, compiles.
	/// </summary>
	[Test]
	public void CreateCompilation_Takes_A_Sample_With_Its_Errors_Marked()
	{
		// Act
		Action act = () => CompilationFactory.CreateCompilation(SourceMarkup.Parse("class C { int M() => {|CS0103:Unknown|}; }"));

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="CompilationFactory.CreateCompilation" />: a sample throws when the compiler reports an error it does
	/// not mark, when it marks an error the compiler does not report, or when it marks another code or place.
	/// </summary>
	[TestCase("class C { int M() => Unknown; }")]
	[TestCase("class C { int M() => {|CS0103:1|}; }")]
	[TestCase("class C { int M() => {|CS1002:Unknown|}; }")]
	[TestCase("class C { {|CS0103:int|} M() => Unknown; }")]
	public void CreateCompilation_Throws_For_An_Error_The_Sample_Does_Not_Mark(string markup)
	{
		// Act
		Action act = () => CompilationFactory.CreateCompilation(SourceMarkup.Parse(markup));

		// Assert
		act
			.Should()
			.ThrowExactly<ArgumentException>();
	}
	#endregion
}
