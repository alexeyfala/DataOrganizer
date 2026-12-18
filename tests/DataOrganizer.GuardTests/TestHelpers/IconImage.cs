namespace DataOrganizer.GuardTests.TestHelpers;

/// <summary>
/// An image of an icon file of the application: where it lies and its bytes.
/// </summary>
/// <param name="Place">The icon file and, inside a container, the image within it.</param>
/// <param name="Bytes">Bytes of the image.</param>
internal sealed record IconImage(string Place, byte[] Bytes);
