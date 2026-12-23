using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="OutsideCallers" /> type.
/// </summary>
[TestFixture]
internal sealed class OutsideCallersTests
{
	#region Methods
	/// <summary>
	/// <see cref="OutsideCallers.IsCalled(IMethodSymbol)" />: the runtime calls a static <c>Main</c>, the installer a
	/// custom action.
	/// </summary>
	[TestCase("class C { static void Main() { } }", "Main", true)]
	[TestCase("class C { void Main() { } }", "Main", false)]
	[TestCase("class CustomActionAttribute : System.Attribute { } class C { [CustomAction] static void M() { } }", "M", true)]
	[TestCase("class C { static void M() { } }", "M", false)]
	public void IsCalled_Tells_A_Method_Called_From_Outside(
		string source,
		string name,
		bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, name);

		// Act
		bool isCalled = OutsideCallers.IsCalled(method);

		// Assert
		isCalled
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="OutsideCallers.IsCalled(INamedTypeSymbol)" />: a type is called from outside for a method called so, or
	/// as a factory of the tools of Entity Framework.
	/// </summary>
	[TestCase("class C { void M() { } static void Main() { } }", true)]
	[TestCase("interface IDesignTimeDbContextFactory<T> { } class C : IDesignTimeDbContextFactory<int> { }", true)]
	[TestCase("interface IFactory<T> { } class C : IFactory<int> { void M() { } }", false)]
	public void IsCalled_Tells_A_Type_Called_From_Outside(string source, bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		INamedTypeSymbol type = compilation.GetTypeByMetadataName("C")!;

		// Act
		bool isCalled = OutsideCallers.IsCalled(type);

		// Assert
		isCalled
			.Should()
			.Be(expected);
	}
	#endregion
}
