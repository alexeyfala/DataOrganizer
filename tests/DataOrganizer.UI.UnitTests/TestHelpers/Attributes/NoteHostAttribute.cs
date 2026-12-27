using System;

namespace DataOrganizer.UI.UnitTests.TestHelpers.Attributes;

/// <summary>
/// Marks a test of the input inside an open note with the view that shows the note.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class NoteHostAttribute : Attribute
{
	#region Properties
	/// <summary>
	/// The window or the user control that shows the note.
	/// </summary>
	public Type View { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteHostAttribute" /> class.
	/// </summary>
	public NoteHostAttribute(Type view) => View = view;
	#endregion
}
