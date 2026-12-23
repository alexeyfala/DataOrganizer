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
/// Tests of <see cref="MessengerCallReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MessengerCallReaderTests
{
	#region Data
	/// <summary>
	/// Library of the messenger, which the samples call.
	/// </summary>
	private static readonly MetadataReference MessengerLibrary =
		MetadataReference.CreateFromFile(typeof(IMessenger).Assembly.Location);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="MessengerCallReader.FindRegistrations" />: a registration comes with its recipient and with the message
	/// it names; one of every message names none.
	/// </summary>
	[TestCase("m.RegisterAll(this)", null)]
	[TestCase("m.Register<A>(this)", "A")]
	[TestCase("m.Register<C, A>(this, (r, x) => { })", "A")]
	public void FindRegistrations_Finds_The_Recipient_And_The_Message(string call, string? message)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(call)),
			references: MessengerLibrary);

		// Act
		MessengerCall found = MessengerCallReader
			.FindRegistrations(compilation)
			.Single();

		// Assert
		found.Recipient!.Name
			.Should()
			.Be("C");

		string? foundMessage = found.Message?.Name;

		foundMessage
			.Should()
			.Be(message);
	}

	/// <summary>
	/// <see cref="MessengerCallReader.FindSends" />: a sent message is found by its type, sent through the interface or
	/// the class of the messenger, on a channel or not.
	/// </summary>
	[TestCase("m.Send(new A())")]
	[TestCase("m.Send<A>()")]
	[TestCase("m.Send(new A(), 1)")]
	[TestCase("WeakReferenceMessenger.Default.Send(new A(), 1)")]
	public void FindSends_Finds_The_Message(string call)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(call)),
			references: MessengerLibrary);

		// Act
		MessengerCall found = MessengerCallReader
			.FindSends(compilation)
			.Single();

		// Assert
		found.Message!.Name
			.Should()
			.Be("A");

		found.Recipient
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="MessengerCallReader.FindSends" />: another call on a messenger and a method of the same name on another
	/// type send no message.
	/// </summary>
	[TestCase("m.Register<A>(this)")]
	[TestCase("Send(new A())")]
	public void FindSends_Leaves_Out_What_Sends_No_Message(string call)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(call)),
			references: MessengerLibrary);

		// Act
		MessengerCall[] found = [.. MessengerCallReader.FindSends(compilation)];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MessengerCallReader.FindSends" />: a call comes with its place.
	/// </summary>
	[Test]
	public void FindSends_Reads_The_Place()
	{
		// Arrange
		MarkedSource source = SourceMarkup.Parse(CreateSample("[|m.Send(new A())|]"));

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(source, references: MessengerLibrary);

		// Act
		MessengerCall found = MessengerCallReader
			.FindSends(compilation)
			.Single();

		// Assert
		found.Location.SourceSpan
			.Should()
			.Be(source.Spans[0]);
	}

	/// <summary>
	/// <see cref="MessengerCallReader.FindSends" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindSends_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample("m.Send(new A())")),
			filePath: filePath,
			references: MessengerLibrary);

		// Act
		MessengerCall[] found = [.. MessengerCallReader.FindSends(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="MessengerCallReader.FindUnregistrations" />: an unregistration comes with its recipient and with the
	/// message it names; one of every message names none.
	/// </summary>
	[TestCase("m.UnregisterAll(this)", null)]
	[TestCase("m.Unregister<A>(this)", "A")]
	public void FindUnregistrations_Finds_The_Recipient_And_The_Message(string call, string? message)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(call)),
			references: MessengerLibrary);

		// Act
		MessengerCall found = MessengerCallReader
			.FindUnregistrations(compilation)
			.Single();

		// Assert
		found.Recipient!.Name
			.Should()
			.Be("C");

		string? foundMessage = found.Message?.Name;

		foundMessage
			.Should()
			.Be(message);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a sample whose class <c>C</c>, a recipient of a message <c>A</c> with a method <c>Send</c> of its own, makes
	/// one call with a messenger <c>m</c> at hand.
	/// </summary>
	private static string CreateSample(string call)
	{
		return $$"""
			using CommunityToolkit.Mvvm.Messaging;

			class A { }

			class C : IRecipient<A>
			{
				public void Receive(A message) { }

				void M(IMessenger m) => {{call}};

				void Send(A message) { }
			}
			""";
	}
	#endregion
}
