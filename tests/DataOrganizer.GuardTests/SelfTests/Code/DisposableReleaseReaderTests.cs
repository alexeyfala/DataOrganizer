using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Linq;
using System.Reactive.Disposables;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="DisposableReleaseReader" /> type.
/// </summary>
[TestFixture]
internal sealed class DisposableReleaseReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="DisposableReleaseReader.IsOwned" />: a member that the type gives only a parameter, another member,
	/// <c>null</c>, <c>default</c> or the value of a <c>using</c> is not its own, nor is a member of the same name in a
	/// type inside it.
	/// </summary>
	[TestCase("object _f; C(object f) { _f = f; }")]
	[TestCase("object _f; object _g; void M() { _f = _g; }")]
	[TestCase("object _f = null!;")]
	[TestCase("object _f = default!;")]
	[TestCase("object _f; void M(object f) { object next = f; _f = next; }")]
	[TestCase("object _f; async Task M() { using CancellationTokenSource next = new(); _f = next; await Run(next.Token); }")]
	[TestCase("object _f; void M() { Interlocked.Exchange(ref _f, null); }")]
	[TestCase("object _f; class N { object _f = new(); }")]
	public void IsOwned_Leaves_A_Value_The_Type_Is_Given(string members)
	{
		// Arrange
		TypeDeclarationSyntax[] parts = ParseType(members);

		// Act
		bool isOwned = DisposableReleaseReader.IsOwned(parts, "_f");

		// Assert
		isOwned
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DisposableReleaseReader.IsOwned" />: a member that the type gives a new object, a collection or the
	/// result of a call, directly, through a local or through <c>Interlocked.Exchange</c>, is its own.
	/// </summary>
	[TestCase("object _f = new();", "_f")]
	[TestCase("object[] _f = [];", "_f")]
	[TestCase("object F { get; } = new();", "F")]
	[TestCase("object _f; C() { _f = Create(); }", "_f")]
	[TestCase("object _f; void M() { this._f = new object(); }", "_f")]
	[TestCase("object _f; void M() { _f ??= Create().DisposeWith(d); }", "_f")]
	[TestCase("object _f; void M() { object next = new(); _f = next; }", "_f")]
	[TestCase("object _f; void M() { object next = new(); Interlocked.Exchange(ref _f, next); }", "_f")]
	[TestCase("object _f; void M(bool b) { _f = b ? null : new(); }", "_f")]
	[TestCase("object _f; async Task M() { _f = await CreateAsync(); }", "_f")]
	public void IsOwned_Takes_A_Value_The_Type_Creates(string members, string memberName)
	{
		// Arrange
		TypeDeclarationSyntax[] parts = ParseType(members);

		// Act
		bool isOwned = DisposableReleaseReader.IsOwned(parts, memberName);

		// Assert
		isOwned
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DisposableReleaseReader.IsReleased" />: a use that releases another object, or the member only in some
	/// case, or adds it to a collection that is no composite disposable of the type, does not release it; nor does a
	/// local taken in one method and disposed under its name in another, nor a type inside it.
	/// </summary>
	[TestCase("IDisposable _f; IDisposable _g; void M() { _g.Dispose(); }", typeof(IDisposable))]
	[TestCase("IObservable<int> _f; void M() { _f.Subscribe(x).DisposeWith(d); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { _f.Clear(); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; List<IDisposable> _list; C() { _list.Add(_f); }", typeof(IDisposable))]
	[TestCase("SerialDisposable _f; void M(bool b) { _f.Disposable = b ? null : Create(); }", typeof(SerialDisposable))]
	[TestCase("IDisposable _f; void M() { IDisposable f = _f; } void N(IDisposable f) { f.Dispose(); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { Interlocked.CompareExchange(ref _f, null, g); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; class N { IDisposable _f; void M() { _f.Dispose(); } }", typeof(IDisposable))]
	public void IsReleased_Leaves_Uses_That_Release_Nothing(string members, Type memberType)
	{
		// Arrange
		TypeDeclarationSyntax[] parts = ParseType(members);

		// Act
		bool isReleased = DisposableReleaseReader.IsReleased(parts, "_f", memberType, ["_disposables"]);

		// Assert
		isReleased
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DisposableReleaseReader.IsReleased" />: each form of release counts, wherever in the type it stands.
	/// </summary>
	[TestCase("IDisposable _f; void M() { _f.Dispose(); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { this._f.Dispose(); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { _f?.Dispose(); }", typeof(IDisposable))]
	[TestCase("IAsyncDisposable _f; async Task M() { await _f.DisposeAsync().ConfigureAwait(false); }", typeof(IAsyncDisposable))]
	[TestCase("IDisposable _f; C() { _f.DisposeWith(d); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; C() { _disposables.Add(_f); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { _f ??= Create().DisposeWith(d); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { using (_f) { } }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { if (_f is not { } f) { return; } f.Dispose(); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { IDisposable f = _f; f?.Dispose(); }", typeof(IDisposable))]
	[TestCase("IDisposable _f; void M() { Cancel(Interlocked.Exchange(ref _f, null)); }", typeof(IDisposable))]
	[TestCase("SerialDisposable _f; void M() { _f.Disposable = null; }", typeof(SerialDisposable))]
	[TestCase("CompositeDisposable _f; void M() { _f.Clear(); }", typeof(CompositeDisposable))]
	public void IsReleased_Takes_Every_Form_Of_Release(string members, Type memberType)
	{
		// Arrange
		TypeDeclarationSyntax[] parts = ParseType(members);

		// Act
		bool isReleased = DisposableReleaseReader.IsReleased(parts, "_f", memberType, ["_disposables"]);

		// Assert
		isReleased
			.Should()
			.BeTrue();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Parses the class <c>C</c> with the members given.
	/// </summary>
	private static TypeDeclarationSyntax[] ParseType(string members)
	{
		return
		[
			.. CSharpSyntaxTree
				.ParseText($"class C {{ {members} }}")
				.GetRoot()
				.DescendantNodes()
				.OfType<TypeDeclarationSyntax>()
				.Take(1)
		];
	}
	#endregion
}
