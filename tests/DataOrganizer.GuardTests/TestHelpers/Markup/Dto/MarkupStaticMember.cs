namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A static member that <c>x:Static</c> reads in markup.
/// </summary>
/// <param name="OwnerName">Name of the type of the member, without its prefix; empty when the markup names no type.</param>
/// <param name="Name">Name of the member.</param>
internal sealed record MarkupStaticMember(string OwnerName, string Name);
