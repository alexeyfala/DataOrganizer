using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads the classes that receive messages of a messenger of the MVVM toolkit.
/// </summary>
internal static class MessageRecipientReader
{
	#region Methods
	/// <summary>
	/// Finds the recipients in the files under the path, every file by default, one for each message: the classes that
	/// implement <see cref="IRecipient{TMessage}" />, an abstract one through its heirs, and those that register a handler.
	/// </summary>
	public static IEnumerable<MessageRecipient> FindRecipients(Compilation compilation, string pathPrefix = "")
	{
		INamedTypeSymbol? recipient = compilation.GetTypeByMetadataName(typeof(IRecipient<>).FullName!);

		return DeclaredTypeReader
			.FindTypes(compilation, pathPrefix)
			.Where(static x => x is { TypeKind: TypeKind.Class, IsAbstract: false })
			.SelectMany(type => ReadInterfaces(type, recipient))
			.Concat(MessengerCallReader
				.FindRegistrations(compilation, pathPrefix)
				.SelectMany(ReadRegistration));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the messages a class receives through the interface of a recipient, its own or one of its base class.
	/// </summary>
	private static IEnumerable<MessageRecipient> ReadInterfaces(INamedTypeSymbol type, INamedTypeSymbol? recipient)
	{
		return type
			.AllInterfaces
			.Where(x => SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, recipient))
			.Select(x => new MessageRecipient
			{
				Location = type.Locations[0],
				Message = x.TypeArguments[0],
				Type = type
			});
	}

	/// <summary>
	/// Reads the message a registration names; none for one that covers every message of its recipient.
	/// </summary>
	private static IEnumerable<MessageRecipient> ReadRegistration(MessengerCall registration)
	{
		if (registration is { Message: { } message, Recipient: INamedTypeSymbol type })
		{
			yield return new()
			{
				Location = registration.Location,
				Message = message,
				Type = type
			};
		}
	}
	#endregion
}
