using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// What the tour asks of the page that carries it (Slice 701 part D1): the grid its layer goes into, whether the shelf is unlocked and free of other layers, each step's real control, and the step's own surface (the menu T2
/// opens). The gallery page fills it in; the tour never reaches into the page.
/// </summary>
internal sealed class TourHost
{
	public required Grid Layer { get; init; }

	public required IDispatcher Dispatcher { get; init; }

	/// <summary>The shelf is unlocked.</summary>
	public required Func<bool> IsGrownUp { get; init; }

	/// <summary>True when another layer (a sheet, the reorder view, a wait, a modal, the language list) is in the way for now.</summary>
	public required Func<bool> IsBlocked { get; init; }

	/// <summary>The real control a step points at, or null while it is not on screen.</summary>
	public required Func<TourStep, View?> TargetOf { get; init; }

	/// <summary>Slice 596: the Books tab is in front; the wait for T2's book holds the lock only then.</summary>
	public required Func<bool> BooksInFront { get; init; }

	/// <summary>Slice 596: the shelf holds a book that is ready, so T2 has a book to ring.</summary>
	public required Func<bool> AnyBookReady { get; init; }

	/// <summary>Slice 596: the books still on their way to the shelf.</summary>
	public required Func<IReadOnlyList<ArrivingBook>> Arrivals { get; init; }

	/// <summary>A step's own surface (the book's menu) is on screen.</summary>
	public required Func<bool> StepSurfaceOpen { get; init; }

	/// <summary>Brings the tab a step needs to the front (T1 the Store, T2 the shelf); run once per step and attach.</summary>
	public required Action<TourStep> Prepare { get; init; }

	/// <summary>Free books on the shelf, whether the free row can be tapped, whether the Store has loaded (T1 is done when a free book lands by any route).</summary>
	public required Func<TourFreeShelf> FreeShelf { get; init; }

	/// <summary>The lock chip at the top (T5 draws its time over it), or null.</summary>
	public required Func<View?> ChipOf { get; init; }

	/// <summary>Asks the page for a layout pass (Slice 760 item 20): the test hook changes the tour's state without a tap, so the tour's narrow rail has to be laid out again by request.</summary>
	public Action? Relayout { get; init; }
}
