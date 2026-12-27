using Avalonia;
using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the messages of the messenger against getting lost on the way from their sender to a recipient. The tests do
/// not count, and the tokens of channels are not compared.
/// </summary>
[Guard]
[TestFixture]
internal sealed class MessageRecipientTests
{
	#region Methods
	/// <summary>
	/// Every message a class receives is sent; another one leaves a dead recipient.
	/// </summary>
	[Test]
	public void Received_Messages_Are_Sent()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		MessageRecipient[] recipients = [.. MessageRecipientReader.FindRecipients(compilation, RepositoryFiles.SourcePrefix)];

		// Act
		HashSet<ITypeSymbol> sent =
		[
			with(SymbolEqualityComparer.Default),
			.. MessengerCallReader
				.FindSends(compilation, RepositoryFiles.SourcePrefix)
				.Select(static x => x.Message)
				.OfType<ITypeSymbol>()
		];

		string[] dead =
		[
			.. recipients
				.Where(x => !sent.Contains(x.Message))
				.Select(static x => Describe(x, "nothing sends"))
		];

		// Assert
		recipients
			.Should()
			.NotBeEmpty();

		dead
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every class that receives a message is registered with the messenger, by itself or by its base class; the interface
	/// alone brings it no message.
	/// </summary>
	[Test]
	public void Recipients_Are_Registered()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		MessageRecipient[] recipients = [.. MessageRecipientReader.FindRecipients(compilation, RepositoryFiles.SourcePrefix)];

		// Act
		MessengerCall[] registrations =
		[
			.. MessengerCallReader.FindRegistrations(compilation, RepositoryFiles.SourcePrefix)
		];

		string[] unregistered =
		[
			.. recipients
				.Where(x => !registrations.Any(call => Covers(call, x)))
				.Select(static x => Describe(x, "it is not registered for"))
		];

		// Assert
		recipients
			.Should()
			.NotBeEmpty();

		unregistered
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every recipient with an end of life, a disposable or an object of Avalonia, is unregistered from the messenger, by
	/// itself or by its base class: until the garbage collector takes it, it would go on answering the messages.
	/// </summary>
	[Test]
	public void Recipients_Are_Unregistered()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		INamedTypeSymbol avaloniaObject = compilation.GetTypeByMetadataName(typeof(AvaloniaObject).FullName!)!;

		MessageRecipient[] recipients =
		[
			.. MessageRecipientReader
				.FindRecipients(compilation, RepositoryFiles.SourcePrefix)
				.Where(x => IsDisposable(x.Type) || TypeHierarchy.DerivesFrom(x.Type, avaloniaObject))
		];

		// Act
		MessengerCall[] unregistrations =
		[
			.. MessengerCallReader.FindUnregistrations(compilation, RepositoryFiles.SourcePrefix)
		];

		string[] left =
		[
			.. recipients
				.Where(x => !unregistrations.Any(call => Covers(call, x)))
				.Select(static x => Describe(x, "it is never unregistered from"))
		];

		// Assert
		recipients
			.Should()
			.NotBeEmpty();

		left
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every message that is sent has a class that receives it; the messenger drops another one without a word.
	/// </summary>
	[Test]
	public void Sent_Messages_Are_Received()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		MessengerCall[] sends = [.. MessengerCallReader.FindSends(compilation, RepositoryFiles.SourcePrefix)];

		// Act
		HashSet<ITypeSymbol> received =
		[
			with(SymbolEqualityComparer.Default),
			.. MessageRecipientReader
				.FindRecipients(compilation, RepositoryFiles.SourcePrefix)
				.Select(static x => x.Message)
		];

		string[] lost =
		[
			.. sends
				.Where(x => !received.Contains(x.Message!))
				.Select(static x => SymbolDescription.Describe(x.Location, $"sends {x.Message!.Name}, which nothing receives"))
		];

		// Assert
		sends
			.Should()
			.NotBeEmpty();

		lost
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a call registers or unregisters a recipient for its message: the call names its class or a base of it
	/// and the message or every one.
	/// </summary>
	private static bool Covers(MessengerCall call, MessageRecipient recipient)
	{
		return call.Recipient is INamedTypeSymbol type
			&& TypeHierarchy.DerivesFrom(recipient.Type, type)
			&& (call.Message is null || SymbolEqualityComparer.Default.Equals(call.Message, recipient.Message));
	}

	/// <summary>
	/// Describes a recipient and what its message lacks.
	/// </summary>
	private static string Describe(MessageRecipient recipient, string lack)
	{
		return SymbolDescription.Describe(
			recipient.Location,
			$"{recipient.Type.Name} receives {recipient.Message.Name}, which {lack}");
	}

	/// <summary>
	/// Tells whether a class is disposed, at once or asynchronously.
	/// </summary>
	private static bool IsDisposable(INamedTypeSymbol type)
	{
		return type.AllInterfaces.Any(static x => x.Name is nameof(IDisposable) or nameof(IAsyncDisposable));
	}
	#endregion
}
