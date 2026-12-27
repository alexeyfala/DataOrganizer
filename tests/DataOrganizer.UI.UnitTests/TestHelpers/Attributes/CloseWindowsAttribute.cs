using Avalonia.Controls;
using DataOrganizer.Shared.Extensions;
using NUnit.Framework.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.TestHelpers.Attributes;

/// <summary>
/// Closes the windows that the headless tests of the assembly leave open.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
internal sealed class CloseWindowsAttribute : Attribute, ITestAction
{
	#region Properties
	/// <inheritdoc />
	public ActionTargets Targets => ActionTargets.Test;
	#endregion

	#region Data
	/// <summary>
	/// Windows shown and not closed yet.
	/// </summary>
	private static readonly HashSet<Window> OpenWindows = [];
	#endregion

	#region Constructors
	/// <summary>
	/// Follows the windows that open and close.
	/// </summary>
	static CloseWindowsAttribute()
	{
		Window
			.WindowOpenedEvent
			.AddClassHandler<Window>(static (x, _) => OpenWindows.Add(x));

		Window
			.WindowClosedEvent
			.AddClassHandler<Window>(static (x, _) => OpenWindows.Remove(x));
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void AfterTest(ITest test)
	{
		// Avalonia gives each test a new application but closes no windows: the dialog host of an open one stays in a static
		// list, where a later test finds it.
		CloseWindows();
	}

	/// <inheritdoc />
	public void BeforeTest(ITest test)
	{
		// No action runs after a headless test that failed, so the next test closes its windows.
		CloseWindows();
	}

	/// <summary>
	/// Closes the windows that are still open.
	/// </summary>
	private static void CloseWindows()
	{
		// A plain test runs on another thread, where a window cannot be closed: the next headless test closes it.
		OpenWindows
			.Where(static x => x.CheckAccess())
			.ToArray()
			.ForEach(static x => x.Close());
	}
	#endregion
}
