using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="EventSubscriptionReader" /> type.
/// </summary>
[TestFixture]
internal sealed class EventSubscriptionReaderTests
{
	#region Data
	/// <summary>
	/// Library of the operators that make an observable of an event.
	/// </summary>
	private static readonly MetadataReference ReactiveLibrary =
		MetadataReference.CreateFromFile(typeof(Observable).Assembly.Location);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="EventSubscriptionReader.FindSubscriptions" />: <c>+=</c> and <c>-=</c> on an event are found whatever
	/// they give it, and on a name that does not bind when they give it a delegate.
	/// </summary>
	[TestCaseSource(nameof(SubscriptionSamples))]
	public void FindSubscriptions_Finds_The_Subscriptions(string source)
	{
		// Arrange
		MarkedSource sample = SourceMarkup.Parse(source);

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(sample);

		// Act
		AssignmentExpressionSyntax[] found = [.. EventSubscriptionReader.FindSubscriptions(compilation)];

		// Assert
		found.Select(static x => x.Span)
			.Should()
			.Equal(sample.Spans);
	}

	/// <summary>
	/// <see cref="EventSubscriptionReader.FindSubscriptions" />: an assignment that adds to a value, and not to an event, is
	/// left out.
	/// </summary>
	[TestCaseSource(nameof(OtherSamples))]
	public void FindSubscriptions_Leaves_Out_What_Is_No_Event(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		AssignmentExpressionSyntax[] found = [.. EventSubscriptionReader.FindSubscriptions(compilation)];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="EventSubscriptionReader.FindSubscriptions" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindSubscriptions_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { event System.Action? E; void M() { E += M; } }"),
			filePath: filePath);

		// Act
		AssignmentExpressionSyntax[] found = [.. EventSubscriptionReader.FindSubscriptions(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="EventSubscriptionReader.IsMadeByObservable" />: the lambdas of the operators that make an observable of
	/// an event subscribe for it.
	/// </summary>
	[TestCase("Observable.FromEventPattern<EventHandler, EventArgs>(x => E += x, x => E -= x)")]
	[TestCase("Observable.FromEventPattern<EventHandler, EventArgs>(x => { E += x; }, x => { E -= x; })")]
	[TestCase("Observable.FromEventPattern(x => E += x, x => E -= x)")]
	[TestCase("Observable.FromEventPattern<EventHandler, EventArgs>(x => {|CS0103:List|}.Tapped += x, x => {|CS0103:List|}.Tapped -= x)")]
	[TestCase("Observable.FromEvent<EventHandler, EventArgs>(x => (_, e) => x(e), x => E += x, x => E -= x)")]
	public void IsMadeByObservable_Accepts_The_Lambdas_Of_The_Operators(string call)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample($"_ = {call};")),
			references: ReactiveLibrary);

		AssignmentExpressionSyntax[] subscriptions = [.. EventSubscriptionReader.FindSubscriptions(compilation)];

		// Act
		bool[] results = [.. subscriptions.Select(x => EventSubscriptionReader.IsMadeByObservable(compilation, x))];

		// Assert
		results
			.Should()
			.Equal(true, true);
	}

	/// <summary>
	/// <see cref="EventSubscriptionReader.IsMadeByObservable" />: a subscription outside those lambdas is made by hand, one
	/// in a lambda of another call or in the handler of an observable too.
	/// </summary>
	[TestCase("E += Handle;")]
	[TestCase("FromEventPattern(x => E += x);")]
	[TestCase("Observable.Create<int>(_ => { E += Handle; return () => { }; });")]
	[TestCase("Observable.Return(1).Subscribe(_ => E += Handle);")]
	[TestCase("Observable.FromEventPattern<EventHandler, EventArgs>(x => Run(() => E += x), _ => { });")]
	public void IsMadeByObservable_Rejects_A_Subscription_Made_By_Hand(string statement)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(CreateSample(statement)),
			references: ReactiveLibrary);

		AssignmentExpressionSyntax subscription = EventSubscriptionReader
			.FindSubscriptions(compilation)
			.Single();

		// Act
		bool result = EventSubscriptionReader.IsMadeByObservable(compilation, subscription);

		// Assert
		result
			.Should()
			.BeFalse();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a sample whose class <c>C</c> runs one statement with an event <c>E</c>, a handler <c>Handle</c> and a method
	/// <c>FromEventPattern</c> of its own at hand.
	/// </summary>
	private static string CreateSample(string statement)
	{
		return $$"""
			using System;
			using System.Reactive.Linq;

			class C
			{
				event EventHandler? E;

				void FromEventPattern(Action<EventHandler> add) { }

				void Handle(object? sender, EventArgs e) { }

				void M() { {{statement}} }

				void Run(Action action) { }
			}
			""";
	}

	/// <summary>
	/// Samples whose assignments reach no event.
	/// </summary>
	private static IEnumerable<TestCaseData> OtherSamples()
	{
		yield return new TestCaseData("class C { int F; void M() { F += 1; F -= 1; } }")
			.SetName("{m}(number)");

		yield return new TestCaseData("class C { string F = string.Empty; void M() { F += 1; } }")
			.SetName("{m}(string)");

		yield return new TestCaseData(
			"""
			struct V { public static V operator +(V a, V b) => a; }
			class C { V F; void M() { F += new V(); } }
			""")
			.SetName("{m}(type with an operator)");

		yield return new TestCaseData("class C { System.Action? F; void M() { F += M; F -= M; } }")
			.SetName("{m}(field of a delegate)");

		yield return new TestCaseData("class C { System.Action? P { get; set; } void M() { P += M; } }")
			.SetName("{m}(property of a delegate)");

		yield return new TestCaseData("class C { void M() { {|CS0103:List|}.Width += 1.0; } }")
			.SetName("{m}(number of a name that does not bind)");

		yield return new TestCaseData("class C { event System.Action? E; void M() { E = M; } }")
			.SetName("{m}(plain assignment)");
	}

	/// <summary>
	/// Samples that subscribe to an event or end a subscription, each place marked.
	/// </summary>
	private static IEnumerable<TestCaseData> SubscriptionSamples()
	{
		yield return new TestCaseData("class C { event System.Action? E; void M() { [|E += M|]; [|E -= M|]; } }")
			.SetName("{m}(method)");

		yield return new TestCaseData("class C { event System.Action? E; void M() { [|E += () => { }|]; [|E += delegate { }|]; } }")
			.SetName("{m}(lambda and anonymous method)");

		yield return new TestCaseData("class C { event System.Action? E; void M(System.Action a) { [|E += a|]; [|E -= a|]; } }")
			.SetName("{m}(delegate variable)");

		yield return new TestCaseData("class C { public event System.Action? E; void H() { } void M(C? c) { c?[|.E += H|]; [|c!.E -= H|]; } }")
			.SetName("{m}(event of another object)");

		yield return new TestCaseData("class C { static event System.Action? E; static void M() { [|C.E += M|]; } }")
			.SetName("{m}(static event)");

		yield return new TestCaseData(
			"""
			class B { event System.Action? E; }
			class C { void M(B b) { [|b.{|CS0122:E|} += M|]; } }
			""")
			.SetName("{m}(event out of reach)");

		yield return new TestCaseData("class C { void M() { [|{|CS0103:List|}.Tapped += M|]; [|{|CS0103:List|}.Tapped -= M|]; } }")
			.SetName("{m}(method for a name that does not bind)");

		yield return new TestCaseData(
			"class C { void M() { [|{|CS0103:List|}.Tapped += (_, _) => { }|]; [|{|CS0103:List|}.Tapped += delegate { }|]; } }")
			.SetName("{m}(lambda and anonymous method for a name that does not bind)");

		yield return new TestCaseData(
			"class C { void M(System.Action a) { [|{|CS0103:List|}.Tapped += a|]; [|{|CS0103:List|}.Tapped += new System.Action(a)|]; } }")
			.SetName("{m}(delegate for a name that does not bind)");
	}
	#endregion
}
