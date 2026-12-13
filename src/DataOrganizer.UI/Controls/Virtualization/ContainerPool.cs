using Avalonia.Controls;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace DataOrganizer.UI.Controls.Virtualization;

/// <summary>
/// Spare item containers, kept by the recycle key each was made for.
/// </summary>
internal sealed class ContainerPool
{
	#region Data
	/// <summary>
	/// Recycle key of each container made for one.
	/// </summary>
	private readonly Dictionary<Control, object> _recycleKeys = [];

	/// <summary>
	/// Spare containers of each recycle key.
	/// </summary>
	private readonly Dictionary<object, Stack<Control>> _spares = [];
	#endregion

	#region Methods
	/// <summary>
	/// Remembers the recycle key of a new container, so it can come back to the pool.
	/// </summary>
	public void Register(Control container, object recycleKey) => _recycleKeys.Add(container, recycleKey);

	/// <summary>
	/// Takes every spare container out of the pool and forgets it, so it cannot come back; the containers in use stay
	/// known.
	/// </summary>
	public IReadOnlyList<Control> TakeSpares()
	{
		Control[] spares = [.. _spares.Values.SelectMany(static x => x)];

		_spares.Clear();

		foreach (Control spare in spares)
		{
			_ = _recycleKeys.Remove(spare);
		}

		return spares;
	}

	/// <summary>
	/// Puts a container back as a spare of its recycle key; <c>false</c> for a container without one, which cannot be
	/// reused.
	/// </summary>
	public bool TryReturn(Control container)
	{
		if (!_recycleKeys.TryGetValue(container, out object? recycleKey))
		{
			return false;
		}

		if (!_spares.TryGetValue(recycleKey, out Stack<Control>? spares))
		{
			spares = [];

			_spares.Add(recycleKey, spares);
		}

		spares.Push(container);

		return true;
	}

	/// <summary>
	/// Takes a spare container of <paramref name="recycleKey" />; <c>false</c> when there is none.
	/// </summary>
	public bool TryTake(object recycleKey, [NotNullWhen(true)] out Control? container)
	{
		container = null;

		return _spares.TryGetValue(recycleKey, out Stack<Control>? spares) && spares.TryPop(out container);
	}
	#endregion
}
