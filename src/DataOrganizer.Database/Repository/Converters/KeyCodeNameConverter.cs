using DataOrganizer.Database.Entities.Serialization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharpHook.Data;

namespace DataOrganizer.Database.Repository.Converters;

/// <summary>
/// Stores a <see cref="KeyCode" /> as its name and reads a name no longer known to the library
/// as <see cref="KeyCode.VcUndefined" />.
/// </summary>
internal sealed class KeyCodeNameConverter : ValueConverter<KeyCode, string>
{
	#region Constructors
	/// <summary>
	/// Sets up the conversion of a key code to its name and back.
	/// </summary>
	public KeyCodeNameConverter() : base(x => x.ToString(), x => Read(x))
	{
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads a stored name, accepting only the exact text that a written name has.
	/// </summary>
	private static KeyCode Read(string name) => EnumNameReader.Read(name, KeyCode.VcUndefined);
	#endregion
}
