using CommunityToolkit.Mvvm.ComponentModel;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Shared.Properties;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Base of the view models of the rows of the records found in a dataset. A hidden value is in the row only while the user
/// has opened it, and one hidden later leaves it.
/// </summary>
internal abstract partial class RecordRowViewModelBase : DatasetRowViewModelBase
{
	#region Properties
	/// <summary>
	/// <c>True</c> when the value is hidden: the row shows the mask and does not hold the value.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Name))]
	[NotifyPropertyChangedFor(nameof(ValueQuery))]
	public partial bool IsHidden { get; private set; }

	/// <inheritdoc cref="RecordMatch.IsLink" />
	public bool IsLink { get; }

	/// <summary>
	/// <c>True</c> once the value was hidden, when found or later: the user can open it in the row and hide it again.
	/// </summary>
	[ObservableProperty]
	public partial bool IsSecret { get; private set; }

	/// <inheritdoc cref="RecordMatch.Key" />
	public string? Key { get; }

	/// <inheritdoc cref="RecordMatch.Note" />
	public string? Note { get; }

	/// <inheritdoc cref="RecordMatch.Position" />
	public int Position { get; }

	/// <summary>
	/// Query of the search.
	/// </summary>
	public TextQuery Query { get; }

	/// <summary>
	/// Value; <c>null</c> for a hidden one.
	/// </summary>
	[ObservableProperty]
	public partial string? Value { get; private set; }

	/// <summary>
	/// Query highlighted in the value; the mask of a hidden value that matches is highlighted whole.
	/// </summary>
	public TextQuery? ValueQuery
	{
		get
		{
			if (!IsHidden)
			{
				return Query;
			}

			return _isValueMatch ? MaskQuery : null;
		}
	}

	/// <summary>
	/// Value as screen readers and UI Automation name it: a hidden one by words.
	/// </summary>
	protected string? NamedValue => IsHidden ? Strings.HiddenText : Value;
	#endregion

	#region Data
	/// <summary>
	/// Query that matches the whole mask of a hidden value.
	/// </summary>
	private static readonly TextQuery MaskQuery = new()
	{
		Text = SecretMask.Text
	};

	/// <inheritdoc cref="RecordMatch.IsValueMatch" />
	private readonly bool _isValueMatch;
	#endregion

	#region Constructors
	/// <summary>
	/// Copies <paramref name="match" /> and does not keep it, as it goes on holding a value hidden later.
	/// </summary>
	protected RecordRowViewModelBase(
		ExplorerItemDtoBase item,
		RecordMatch match,
		TextQuery query) : base(item, match.Group is null ? 0 : 1)
	{
		_isValueMatch = match.IsValueMatch;

		IsHidden = match.IsHidden;

		IsLink = match.IsLink;

		IsSecret = match.IsHidden;

		Key = match.Key;

		Note = match.Note;

		Position = match.Position;

		Query = query;

		Value = match.Value;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public override RecordTarget CreateTarget(TextQuery query)
	{
		return new()
		{
			IsGroup = false,
			Name = Key,
			NoteOffset = null,
			Position = Position,
			Query = query
		};
	}

	/// <summary>
	/// Forgets the value and shows its mask.
	/// </summary>
	public void HideValue()
	{
		Value = null;

		IsHidden = true;

		IsSecret = true;
	}

	/// <summary>
	/// Takes the value the user has opened and shows it.
	/// </summary>
	public void ShowValue(string value)
	{
		Value = value;

		IsHidden = false;
	}
	#endregion
}
