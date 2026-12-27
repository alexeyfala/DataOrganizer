namespace DataOrganizer.UI.Interfaces;

/// <summary>
/// View model of a dialog that can hold protected contents or a password.
/// </summary>
internal interface ISensitiveDialog
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the dialog holds protected contents or a password.
	/// </summary>
	bool IsSensitive { get; }
	#endregion
}
