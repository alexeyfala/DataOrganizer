using DataOrganizer.Database.Entities.Serialization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharpHook.Data;

namespace DataOrganizer.Database.Repository.Converters;

/// <summary>
/// Stores an <see cref="EventMask" /> as its name and reads a name no longer known to the library
/// as <see cref="EventMask.None" />.
/// </summary>
internal sealed class EventMaskNameConverter : ValueConverter<EventMask, string>
{
	#region Constructors
	/// <summary>
	/// Sets up the conversion of a mask to its name and back.
	/// </summary>
	public EventMaskNameConverter() : base(x => x.ToString(), x => Read(x))
	{
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads a stored name, accepting only the exact text that a written name has.
	/// </summary>
	private static EventMask Read(string name) => EnumNameReader.Read(name, EventMask.None);
	#endregion
}
