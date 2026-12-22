using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="MessageRecipientReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MessageRecipientReaderTests
{
	#region Data
	/// <summary>
	/// Library of the messenger, which the samples receive messages from.
	/// </summary>
	private static readonly MetadataReference MessengerLibrary =
		MetadataReference.CreateFromFile(typeof(IMessenger).Assembly.Location);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="MessageRecipientReader.FindRecipients" />: a class that receives a message through the interface, its own
	/// or one of its abstract base class, or by a handler is found with the message and with its place.
	/// </summary>
	[TestCase("class [|C|] : IRecipient<A> { public void Receive(A message) { } }")]
	[TestCase("abstract class B : IRecipient<A> { public void Receive(A message) { } } class [|C|] : B { }")]
	[TestCase("class C { void M(IMessenger m) => [|m.Register<C, A>(this, (r, x) => { })|]; }")]
	public void FindRecipients_Finds_The_Class_And_The_Message(string code)
	{
		// Arrange
		MarkedSource source = SourceMarkup.Parse(CreateSample(code));

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(source, references: MessengerLibrary);

		// Act
		MessageRecipient found = MessageRecipientReader
			.FindRecipients(compilation)
			.Single();

		// Assert
		found.Type.Name
			.Should()
			.Be("C");

		found.Message.Name
			.Should()
			.Be("A");

		found.Location.SourceSpan
			.Should()
			.Be(source.Spans[0]);
	}

	/// <summary>
	/// <see cref="MessageRecipientReader.FindRecipients" />: a class that implements another interface or
	/// registers itself for every message without the interface receives none.
	/// </summary>
	[TestCase("interface I<T> { } class C : I<A> { }")]
	[TestCase("class C { void M(IMessenger m) => m.RegisterAll(this); }")]
	public void FindRecipients_Leaves_Out_What_Receives_No_Message(string code)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(code)),
			references: MessengerLibrary);

		// Act
		MessageRecipient[] found = [.. MessageRecipientReader.FindRecipients(compilation)];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MessageRecipientReader.FindRecipients" />: only the files under the given path are searched, for the
	/// interface and for a handler.
	/// </summary>
	[TestCase("src/Sample.cs", 2)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindRecipients_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(
				"""
				class C : IRecipient<A> { public void Receive(A message) { } }

				class D { void M(IMessenger m) => m.Register<D, A>(this, (r, x) => { }); }
				""")),
			filePath: filePath,
			references: MessengerLibrary);

		// Act
		MessageRecipient[] found = [.. MessageRecipientReader.FindRecipients(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a sample of the given code next to a message <c>A</c>.
	/// </summary>
	private static string CreateSample(string code)
	{
		return $$"""
			using CommunityToolkit.Mvvm.Messaging;

			class A { }

			{{code}}
			""";
	}
	#endregion
}
