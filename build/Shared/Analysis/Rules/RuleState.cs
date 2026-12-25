namespace DataOrganizer.Build;

/// <summary>
/// What a rule does at its level.
/// </summary>
internal enum RuleState
{
	/// <summary>
	/// The rule is off.
	/// </summary>
	Off,

	/// <summary>
	/// The rule only hints in the editor; the build says nothing.
	/// </summary>
	Hint,

	/// <summary>
	/// The rule reports a warning or an error.
	/// </summary>
	On
}
