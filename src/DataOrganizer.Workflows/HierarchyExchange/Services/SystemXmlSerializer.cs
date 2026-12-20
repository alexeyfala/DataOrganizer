using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace DataOrganizer.Workflows.HierarchyExchange.Services;

/// <summary>
/// Reads and writes Xml through <see cref="XmlSerializer" />.
/// </summary>
public sealed class SystemXmlSerializer : IXmlSerializer
{
	#region Methods
	/// <inheritdoc />
	public T? Deserialize<T>(XDocument document)
	{
		XmlSerializer serializer = new(typeof(T));

		using XmlReader documentReader = document.CreateReader();

		// Stryker disable once Initializer,Boolean : the settings spell out the defaults of the reader
		using XmlReader xmlReader = XmlReader.Create(documentReader, new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			Async = false
		});

		return (T?)serializer.Deserialize(xmlReader);
	}

	/// <inheritdoc />
	public async Task<XDocument> LoadDocumentAsync(Stream stream, CancellationToken token = default)
	{
		using XmlReader xmlReader = XmlReader.Create(stream, new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			Async = true
		});

		return await XDocument
			.LoadAsync(xmlReader, LoadOptions.None, token)
			.ConfigureAwait(false);
	}

	/// <inheritdoc />
	public void Serialize<T>(Stream stream, T value)
	{
		XmlSerializer serializer = new(typeof(T));

		serializer.Serialize(stream, value);
	}
	#endregion
}
