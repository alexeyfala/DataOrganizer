using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="CompiledMarkupReader" /> type.
/// </summary>
[TestFixture]
internal sealed class CompiledMarkupReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="CompiledMarkupReader.ReadCalledMethods" />: the calls of the code that the compiler of the markup writes
	/// are read; those of other code are not.
	/// </summary>
	[TestCaseSource(nameof(CallSamples))]
	public void ReadCalledMethods_Reads_The_Calls_Of_The_Markup(string source, params string[] expected)
	{
		// Arrange
		Assembly assembly = LoadMarkup(source);

		// Act
		string[] called =
		[
			.. CompiledMarkupReader
				.ReadCalledMethods(assembly)
				.Select(static x => $"{x.DeclaringType!.Name}.{x.Name}")
		];

		// Assert
		called
			.Should()
			.Equal(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of code that reads the property <c>P</c>, each with the methods that its markup calls.
	/// </summary>
	private static IEnumerable<TestCaseData> CallSamples()
	{
		yield return new TestCaseData(
			"class C { public int P => 0; } namespace CompiledAvaloniaXaml { class X { static int N(C c) => c.P; } }", "C.get_P")
			.SetName("{m}(shared code)");

		yield return new TestCaseData(
			"""
			using System.Runtime.CompilerServices;

			class C { public int P => 0; }
			class V { [CompilerGenerated] class T { static int Build_1(C c) => c.P; } }
			""",
			"C.get_P")
			.SetName("{m}(template)");

		yield return new TestCaseData(
			"class C { public int P => 0; } class V { static int _XamlIlPopulate(C c) => c.P; }", "C.get_P")
			.SetName("{m}(object with a class)");

		yield return new TestCaseData("class C { public int P => 0; } class V { static int N(C c) => c.P; }")
			.SetName("{m}(other code)");

		yield return new TestCaseData("class C { public int P => 0; } class V { static int Build_1(C c) => c.P; }")
			.SetName("{m}(other code named as a template)");

		yield return new TestCaseData(
			"""
			class C { public int P => 0; }
			class V { static System.Func<C, int> N() => c => c.P; }
			""")
			.SetName("{m}(lambda of other code)");
	}

	/// <summary>
	/// Compiles a sample and loads it with <c>!</c>, which no name in C# may hold, in place of the <c>_</c> that starts
	/// <c>_XamlIl</c>.
	/// </summary>
	private static Assembly LoadMarkup(string source)
	{
		byte[] image = CompilationFactory.Emit(CompilationFactory.CreateCompilation(SourceMarkup.Parse(source)));

		int index = image
			.AsSpan()
			.IndexOf("_XamlIl"u8);

		if (index >= 0)
		{
			image[index] = (byte)'!';
		}

		return Assembly.Load(image);
	}
	#endregion
}
