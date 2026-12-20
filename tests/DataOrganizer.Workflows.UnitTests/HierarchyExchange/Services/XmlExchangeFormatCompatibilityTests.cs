using AwesomeAssertions;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Workflows.HierarchyExchange.Services;
using SharpHook.Data;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DataOrganizer.Workflows.UnitTests.HierarchyExchange.Services;

/// <summary>
/// Guards that the XML export files left by an earlier build still open.
/// </summary>
[TestFixture]
internal sealed class XmlExchangeFormatCompatibilityTests
{
	#region Data
	/// <summary>
	/// Export of a folder and of a favorite file with two hotkeys inside it, as an earlier build wrote it.
	/// </summary>
	private const string RecordedExport = """
		<?xml version="1.0" encoding="utf-8"?>
		<ArrayOfEntry xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
		  <Entry xsi:type="Folder">
		    <Id>6f1c2d3e-4a5b-4c6d-8e7f-a0b1c2d3e4f5</Id>
		    <Index>0</Index>
		    <Kind>Folder</Kind>
		    <Name>Folder</Name>
		    <ParentId xsi:nil="true" />
		  </Entry>
		  <Entry xsi:type="File">
		    <Id>0a1b2c3d-4e5f-4a6b-9c7d-8e9fa0b1c2d3</Id>
		    <Index>0</Index>
		    <Kind>File</Kind>
		    <Name>File.txt</Name>
		    <ParentId>6f1c2d3e-4a5b-4c6d-8e7f-a0b1c2d3e4f5</ParentId>
		    <Contents>dGV4dA==</Contents>
		    <Hotkeys>
		      <Hotkey>
		        <Id>11111111-2222-4333-8444-555555555555</Id>
		        <Index>0</Index>
		        <Code>VcF13</Code>
		        <Mask>LeftShift LeftCtrl</Mask>
		        <OwnerId>0a1b2c3d-4e5f-4a6b-9c7d-8e9fa0b1c2d3</OwnerId>
		      </Hotkey>
		      <Hotkey>
		        <Id>66666666-7777-4888-9999-aaaaaaaaaaaa</Id>
		        <Index>1</Index>
		        <Code>VcA</Code>
		        <Mask>LeftAlt</Mask>
		        <OwnerId>0a1b2c3d-4e5f-4a6b-9c7d-8e9fa0b1c2d3</OwnerId>
		      </Hotkey>
		    </Hotkeys>
		    <IsFavorite>true</IsFavorite>
		  </Entry>
		</ArrayOfEntry>
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SystemXmlSerializer.Deserialize{T}(XDocument)" />, <see cref="SystemXmlSerializer.LoadDocumentAsync" />:
	/// the objects of an export that an earlier build wrote are read whole, each as its own kind, the hotkeys of a file in
	/// their order.
	/// </summary>
	[Test]
	public async Task Deserialize_Reads_The_Export_Of_An_Earlier_Build()
	{
		// Arrange
		SystemXmlSerializer sut = new();

		await using StringStream stream = new(RecordedExport, Encoding.UTF8);

		XDocument document = await sut.LoadDocumentAsync(stream);

		// Act
		ExplorerItemBase[]? result = sut.Deserialize<ExplorerItemBase[]>(document);

		// Assert
		result
			.Should()
			.BeEquivalentTo(
				new ExplorerItemBase[]
				{
					new FolderEntity
					{
						Id = new("6f1c2d3e-4a5b-4c6d-8e7f-a0b1c2d3e4f5"),
						Kind = EntityKind.Folder,
						Name = "Folder"
					},
					new FileEntity
					{
						Contents = "text"u8.ToArray(),
						Hotkeys =
						[
							new()
							{
								Code = KeyCode.VcF13,
								Id = new("11111111-2222-4333-8444-555555555555"),
								Mask = EventMask.LeftCtrl | EventMask.LeftShift,
								OwnerId = new("0a1b2c3d-4e5f-4a6b-9c7d-8e9fa0b1c2d3")
							},
							new()
							{
								Code = KeyCode.VcA,
								Id = new("66666666-7777-4888-9999-aaaaaaaaaaaa"),
								Index = 1,
								Mask = EventMask.LeftAlt,
								OwnerId = new("0a1b2c3d-4e5f-4a6b-9c7d-8e9fa0b1c2d3")
							}
						],
						Id = new("0a1b2c3d-4e5f-4a6b-9c7d-8e9fa0b1c2d3"),
						IsFavorite = true,
						Kind = EntityKind.File,
						Name = "File.txt",
						ParentId = new("6f1c2d3e-4a5b-4c6d-8e7f-a0b1c2d3e4f5")
					}
				},
				static x => x
					.PreferringRuntimeMemberTypes()
					.WithStrictOrdering());
	}
	#endregion
}
