using NUnit.Framework;
using System;

namespace DataOrganizer.TestSupport.Guards.Attributes;

/// <summary>
/// Puts a test into the <c>Guard</c> category: it checks the repository itself instead of
/// exercising the application, so a run can leave it out with <c>--filter TestCategory!=Guard</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class GuardAttribute : CategoryAttribute;
