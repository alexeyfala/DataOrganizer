using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="InstallerCustomActions" /> type.
/// </summary>
[TestFixture]
internal sealed class InstallerCustomActionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="InstallerCustomActions.IsCustomAction" />: a method with the attribute of a custom action is one, also
	/// when the compilation lacks the library of the attribute; a method with another attribute is none.
	/// </summary>
	[TestCase("class CustomActionAttribute : System.Attribute { } class C { [CustomAction] public static void M() { } }", true)]
	[TestCase("class C { [{|CS0246:{|CS0246:CustomAction|}|}] public static void M() { } }", true)]
	[TestCase("class OtherAttribute : System.Attribute { } class C { [Other] public static void M() { } }", false)]
	public void IsCustomAction_Tells_A_Method_With_The_Attribute(string source, bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, "M");

		// Act
		bool isCustomAction = InstallerCustomActions.IsCustomAction(method);

		// Assert
		isCustomAction
			.Should()
			.Be(expected);
	}
	#endregion
}
