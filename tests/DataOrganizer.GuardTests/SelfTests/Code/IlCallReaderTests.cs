using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="IlCallReader" /> type.
/// </summary>
[TestFixture]
internal sealed class IlCallReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="IlCallReader.ReadBuiltTypes" />: each class the code builds with <c>new</c> is read once, a generic one
	/// as its definition; a call of a base constructor builds nothing.
	/// </summary>
	[TestCaseSource(nameof(BuildSamples))]
	public void ReadBuiltTypes_Reads_The_Classes_Built_With_New(string source, params string[] expected)
	{
		// Arrange
		Assembly assembly = CompilationFactory.LoadAssembly(CompilationFactory.CreateCompilation(SourceMarkup.Parse(source)));

		// Act
		string[] built =
		[
			.. IlCallReader
				.ReadBuiltTypes(assembly)
				.Where(x => x.Assembly == assembly)
				.Select(static x => x.Name)
		];

		// Assert
		built
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="IlCallReader.ReadCalledMethods" />: a generic method and a method of a generic type are read as
	/// declared.
	/// </summary>
	[TestCaseSource(nameof(GenericSamples))]
	public void ReadCalledMethods_Reads_A_Generic_Method_As_Declared(string source, string typeName)
	{
		// Arrange
		Assembly assembly = CompilationFactory.LoadAssembly(CompilationFactory.CreateCompilation(SourceMarkup.Parse(source)));

		MethodInfo declared = assembly
			.GetType(typeName)!
			.GetMethod("M")!;

		// Act
		MethodInfo[] called =
		[
			.. IlCallReader
				.ReadCalledMethods(assembly)
				.Where(x => x.DeclaringType!.Assembly == assembly && !x.DeclaringType.IsDefined(typeof(CompilerGeneratedAttribute)))
		];

		// Assert
		called
			.Should()
			.Equal(declared);
	}

	/// <summary>
	/// <see cref="IlCallReader.ReadCalledMethods" />: each method the code calls, takes as a delegate or loads as a handle
	/// is read once, from a lambda and an asynchronous method too, the methods the compiler writes aside; a constructor is
	/// no called method.
	/// </summary>
	[TestCaseSource(nameof(CallSamples))]
	public void ReadCalledMethods_Reads_The_Methods_The_Code_Names(string source, params string[] expected)
	{
		// Arrange
		Assembly assembly = CompilationFactory.LoadAssembly(CompilationFactory.CreateCompilation(SourceMarkup.Parse(source)));

		// Act
		string[] called =
		[
			.. IlCallReader
				.ReadCalledMethods(assembly)
				.Where(x => x.DeclaringType!.Assembly == assembly && !x.DeclaringType.IsDefined(typeof(CompilerGeneratedAttribute)))
				.Select(static x => $"{x.DeclaringType!.Name}.{x.Name}")
		];

		// Assert
		called
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="IlCallReader.ReadCalls" />: a call of <c>M</c> comes once for each type whose code calls it, a call in
	/// a lambda with the type the compiler nests in the type of the source.
	/// </summary>
	[TestCaseSource(nameof(CallerSamples))]
	public void ReadCalls_Takes_The_Types_That_Call_A_Method(string source, params string[] expected)
	{
		// Arrange
		Assembly assembly = CompilationFactory.LoadAssembly(CompilationFactory.CreateCompilation(SourceMarkup.Parse(source)));

		// Act
		CompiledCall[] calls = [.. IlCallReader.ReadCalls(assembly)];

		// Assert
		calls.Where(static x => x.Method.Name == "M").Select(static x => x.Caller.FullName)
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="IlCallReader.ReadMethodsCalledBy" />: only the calls of the chosen methods are read.
	/// </summary>
	[Test]
	public void ReadMethodsCalledBy_Leaves_Out_The_Calls_Of_Other_Methods()
	{
		// Arrange
		Assembly assembly = CompilationFactory.LoadAssembly(CompilationFactory.CreateCompilation(SourceMarkup.Parse(
			"class C { static void M() { } static void N() { } static void A() => M(); static void B() => N(); }")));

		// Act
		string[] called =
		[
			.. IlCallReader
				.ReadMethodsCalledBy(assembly, static x => x.Name == "A")
				.Select(static x => x.Name)
		];

		// Assert
		called
			.Should()
			.Equal("M");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of code that builds classes, each with the names of the classes it builds.
	/// </summary>
	private static IEnumerable<TestCaseData> BuildSamples()
	{
		yield return new TestCaseData("class C { static C N() => new(); }", "C")
			.SetName("{m}(new)");

		yield return new TestCaseData("class C<T> { static C<int> N() => new(); static C<string> O() => new(); }", "C`1")
			.SetName("{m}(generic class)");

		yield return new TestCaseData("class B { } class C : B { }")
			.SetName("{m}(call of a base constructor)");
	}

	/// <summary>
	/// Samples of code that calls the method <c>M</c>, each with the full names of the types that call it.
	/// </summary>
	private static IEnumerable<TestCaseData> CallerSamples()
	{
		yield return new TestCaseData("class C { static void M() { } static void A() { M(); M(); } static void B() => M(); }", "C")
			.SetName("{m}(own type)");

		yield return new TestCaseData(
			"class C { public static void M() { } } class D { void A() => C.M(); class E { E() => C.M(); } }",
			"D",
			"D+E")
			.SetName("{m}(other types)");

		yield return new TestCaseData("class C { static void M() { } System.Action A() => static () => M(); }", "C+<>c")
			.SetName("{m}(lambda)");
	}

	/// <summary>
	/// Samples of code that names methods, each with the methods it calls, takes as a delegate or loads as a handle.
	/// </summary>
	private static IEnumerable<TestCaseData> CallSamples()
	{
		yield return new TestCaseData("class C { static void M() { } static void N() { M(); M(); } }", "C.M")
			.SetName("{m}(call)");

		yield return new TestCaseData("class C { public virtual void M() { } } class D { void N(C c) => c.M(); }", "C.M")
			.SetName("{m}(virtual call)");

		yield return new TestCaseData("class C { static void M() { } System.Action N() => M; }", "C.M")
			.SetName("{m}(delegate)");

		yield return new TestCaseData("class C { public virtual void M() { } System.Action N() => M; }", "C.M")
			.SetName("{m}(virtual delegate)");

		yield return new TestCaseData(
			"class C { public static void M() { } System.Linq.Expressions.Expression<System.Action> N() => () => M(); }", "C.M")
			.SetName("{m}(expression tree)");

		yield return new TestCaseData("class C { static void M() { } System.Action N() => () => M(); }", "C.M")
			.SetName("{m}(lambda)");

		yield return new TestCaseData(
			"""
			class C
			{
				static void M() { }

				async System.Threading.Tasks.Task N()
				{
					await System.Threading.Tasks.Task.Yield();

					M();
				}
			}
			""", "C.M")
			.SetName("{m}(asynchronous method)");

		yield return new TestCaseData("class C { static C N() => new(); }")
			.SetName("{m}(constructor)");
	}

	/// <summary>
	/// Samples of code that calls the generic method <c>M</c>, or the method <c>M</c> of a generic type, each with the
	/// name of the type that declares it.
	/// </summary>
	private static IEnumerable<TestCaseData> GenericSamples()
	{
		yield return new TestCaseData("class C { public static void M<T>() { } static void N() => M<int>(); }", "C")
			.SetName("{m}(generic method)");

		yield return new TestCaseData("class C<T> { public void M() { } } class D { void N(C<int> c) => c.M(); }", "C`1")
			.SetName("{m}(method of a generic type)");
	}
	#endregion
}
