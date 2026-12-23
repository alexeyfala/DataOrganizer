using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="DataContractReader" /> type.
/// </summary>
[TestFixture]
internal sealed class DataContractReaderTests
{
	#region Data
	/// <summary>
	/// Stand-ins of the libraries under their own names, which the reader knows the libraries by.
	/// </summary>
	private const string LibrarySource =
		"""
		namespace System.Text.Json
		{
			public static class JsonSerializer
			{
				public static T Deserialize<T>(string json) => default!;

				public static string Serialize<T>(T value) => string.Empty;
			}
		}

		namespace System.Xml.Serialization
		{
			public class XmlSerializer
			{
				public XmlSerializer(System.Type type) { }
			}
		}

		namespace Mapster
		{
			public static class TypeAdapter
			{
				public static T Adapt<T>(this object source) => default!;
			}
		}

		namespace Microsoft.EntityFrameworkCore
		{
			public class ModelBuilder
			{
				public void Entity<T>() { }
			}
		}

		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DataContractReader.FindTypes" />: the declared types the code hands to the libraries are found, followed
	/// through generic code that passes them on, with the types of their properties, their base classes and the classes
	/// that derive from them.
	/// </summary>
	[TestCaseSource(nameof(ContractSamples))]
	public void FindTypes_Finds_The_Types_The_Libraries_Take(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(LibrarySource + source));

		// Act
		string[] found =
		[
			.. DataContractReader
				.FindTypes(compilation)
				.Select(static x => x.Name)
		];

		// Assert
		found
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="DataContractReader.FindTypes" />: a type the code uses without handing it to a library, and the type of
	/// a static property of a contract, are no contracts.
	/// </summary>
	[TestCase("class D { } class C { System.Collections.Generic.List<D> N() => new(); }")]
	[TestCase("class E { } class D { public static E P { get; } = new(); } class C { string N(D d) => System.Text.Json.JsonSerializer.Serialize(d); }", "D")]
	public void FindTypes_Leaves_Out_What_No_Library_Takes(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(LibrarySource + source));

		// Act
		string[] found =
		[
			.. DataContractReader
				.FindTypes(compilation)
				.Select(static x => x.Name)
		];

		// Assert
		found
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="DataContractReader.FindTypes" />: only the files under the given path hand types to the libraries.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindTypes_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(LibrarySource + "class D { } class C { string N(D d) => System.Text.Json.JsonSerializer.Serialize(d); }"),
			filePath: filePath);

		// Act
		INamedTypeSymbol[] found = [.. DataContractReader.FindTypes(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of code that hands types to the libraries, each with the names of the contracts found.
	/// </summary>
	private static IEnumerable<TestCaseData> ContractSamples()
	{
		yield return new TestCaseData("class D { } class C { string N(D d) => System.Text.Json.JsonSerializer.Serialize(d); }", "D")
			.SetName("{m}(inferred type argument)");

		yield return new TestCaseData("class D { } class C { D[] N() => System.Text.Json.JsonSerializer.Deserialize<D[]>(string.Empty); }", "D")
			.SetName("{m}(element of an array)");

		yield return new TestCaseData(
			"class D { } class C { System.Collections.Generic.List<D> N() => System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<D>>(string.Empty); }",
			"D")
			.SetName("{m}(type argument of a collection)");

		yield return new TestCaseData("class D { } class C { object N() => new System.Xml.Serialization.XmlSerializer(typeof(D)); }", "D")
			.SetName("{m}(XmlSerializer)");

		yield return new TestCaseData("class D { } class C { D N(object o) => Mapster.TypeAdapter.Adapt<D>(o); }", "D")
			.SetName("{m}(Mapster)");

		yield return new TestCaseData("class D { } class C { void N(Microsoft.EntityFrameworkCore.ModelBuilder b) => b.Entity<D>(); }", "D")
			.SetName("{m}(Entity Framework Core)");

		yield return new TestCaseData("class D { } class C { string W<T>(T v) => System.Text.Json.JsonSerializer.Serialize(v); string N(D d) => W(d); }", "D")
			.SetName("{m}(generic method)");

		yield return new TestCaseData(
			"""
			class D { }

			interface I
			{
				string W<T>(T v);
			}

			class S : I
			{
				public string W<T>(T v) => System.Text.Json.JsonSerializer.Serialize(v);
			}

			class C
			{
				string N(I i, D d) => i.W(d);
			}
			""",
			"D")
			.SetName("{m}(generic method of an interface)");

		yield return new TestCaseData(
			"""
			class D { }

			interface I
			{
				string W<T>(T v);
			}

			class S : I
			{
				string I.W<T>(T v) => System.Text.Json.JsonSerializer.Serialize(v);
			}

			class C
			{
				string N(I i, D d) => i.W(d);
			}
			""",
			"D")
			.SetName("{m}(explicit implementation of an interface)");

		yield return new TestCaseData(
			"""
			class D { }

			interface I
			{
				string W<T>(T v);
			}

			class B
			{
				public string W<T>(T v) => System.Text.Json.JsonSerializer.Serialize(v);
			}

			class S : B, I { }

			class C
			{
				string N(I i, D d) => i.W(d);
			}
			""",
			"D")
			.SetName("{m}(interface of a derived class)");

		yield return new TestCaseData("class D { } class R<T> { public string W(T v) => System.Text.Json.JsonSerializer.Serialize(v); } class S : R<D> { }", "D")
			.SetName("{m}(generic base class)");

		yield return new TestCaseData("class E { } class D { public E P { get; set; } = null!; } class C { string N(D d) => System.Text.Json.JsonSerializer.Serialize(d); }", "D", "E")
			.SetName("{m}(type of a property)");

		yield return new TestCaseData("class B { } class D : B { } class F : D { } class C { string N(D d) => System.Text.Json.JsonSerializer.Serialize(d); }", "B", "D", "F")
			.SetName("{m}(base and derived classes)");
	}
	#endregion
}
