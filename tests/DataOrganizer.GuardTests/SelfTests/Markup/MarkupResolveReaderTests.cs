using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupResolveReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupResolveReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupResolveReader.FindConsumers" />: the service is found by its type, given by position or by name, in
	/// a nested markup extension too.
	/// </summary>
	[TestCase("{m:Resolve {x:Type n:IA}}")]
	[TestCase("{m:Resolve Type={x:Type n:IA}}")]
	[TestCase("{Binding P, Converter={m:Resolve {x:Type n:IA}}}")]
	public void FindConsumers_Finds_The_Service_The_Markup_Takes(string value)
	{
		// Act
		ServiceConsumer[] found = FindConsumers(value);

		// Assert
		found.Select(static x => x.Service.Name)
			.Should()
			.Equal("IA");
	}

	/// <summary>
	/// <see cref="MarkupResolveReader.FindConsumers" />: another markup extension and a type the code does not declare give
	/// no service.
	/// </summary>
	[TestCase("{m:Other {x:Type n:IA}}")]
	[TestCase("{m:Resolve {x:Type n:IMissing}}")]
	[TestCase("{m:Resolve}")]
	public void FindConsumers_Leaves_Out_What_Takes_No_Service(string value)
	{
		// Act
		ServiceConsumer[] found = FindConsumers(value);

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MarkupResolveReader.FindConsumers" />: a service taken under a key comes with the key, a literal or a
	/// constant; the key of a member that is no constant stays unknown.
	/// </summary>
	[TestCase("{m:Resolve {x:Type n:IA}}", false, null)]
	[TestCase("{m:Resolve {x:Type n:IA}, Key=k}", true, "k")]
	[TestCase("{m:Resolve {x:Type n:IA}, Key={x:Static n:K.Constant}}", true, "c")]
	[TestCase("{m:Resolve {x:Type n:IA}, Key={x:Static n:K.Property}}", true, null)]
	public void FindConsumers_Reads_The_Key(
		string value,
		bool isKeyed,
		string? key)
	{
		// Act
		ServiceConsumer found = FindConsumers(value).Single();

		// Assert
		found.IsKeyed
			.Should()
			.Be(isKeyed);

		found.Key
			.Should()
			.Be(key);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the services that an attribute of the given value takes, next to an interface <c>IA</c> and a class <c>K</c>
	/// with keys.
	/// </summary>
	private static ServiceConsumer[] FindConsumers(string value)
	{
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(
			"""
			namespace N
			{
				interface IA { }

				static class K
				{
					public const string Constant = "c";

					public static string Property => Constant;
				}
			}
			"""));

		XDocument document = XDocument.Parse(
			$"<E xmlns:m=\"using:N.Markup\" xmlns:n=\"using:N\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" P=\"{value}\" />");

		return [.. MarkupResolveReader.FindConsumers(compilation, document)];
	}
	#endregion
}
