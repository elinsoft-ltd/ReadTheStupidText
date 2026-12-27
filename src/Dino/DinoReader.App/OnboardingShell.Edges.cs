using DinoReader.Core;

namespace DinoReader;

// Slice 757 item 1 (boards duo_O1, O2, O6): on an open foldable a left pane that fills its side (the logo, the notifications panel) runs to the bottom screen edge, while the step side (the foot with its buttons, over the scrolling lists) still clears the home indicator and Android's navigation bar.
// The pages and every layout between them and the shell keep a Container inset on all edges, and each layout asks for its own (ShelfEdges): so while paired, the bottom edge is freed on the page, the layouts above the shell, the shell and such a pane with all it holds;
// the foot host keeps its default, so it keeps the inset for itself. So does a pane whose picture is a card with a margin (the listen and voice steps): the words panel stands at the card's bottom.
// Unpaired shapes get back exactly what each one had. Side and top edges are not touched.
internal sealed partial class OnboardingShell
{
	private readonly Dictionary<Element, SafeAreaEdges> _bottomKept = [];

	// Called by Place: frees the bottom edge for a paired shape, or gives back what was there.
	private void ApplyBottomEdge(bool paired)
	{
		foreach (Element element in BottomEdgeElements(paired))
		{
			SetBottomFree(element, paired);
		}

		if (!paired)
		{
			foreach (Element kept in _bottomKept.Keys.ToList())
			{
				SetBottomFree(kept, false); // a layout that left the tree since
			}
		}
	}

	// The shell, what stands above it up to its page, and a left pane that reaches the bottom with all it holds.
	private IEnumerable<Element> BottomEdgeElements(bool paired)
	{
		List<Element> elements = [];
		for (Element? up = this; up is not null; up = up.Parent)
		{
			elements.Add(up);
			if (up is Page)
			{
				break;
			}
		}

		if (paired && OnboardingLayout.PairedPaneReachesBottom(RightIsPicture, PictureMargin))
		{
			Layout? pane = RightIsPicture ? _rightHost : _logo;
			if (pane is not null)
			{
				elements.AddRange(((IVisualTreeElement)pane).GetVisualTreeDescendants().OfType<Element>()); // layouts, and the picture's scroll view and borders
				elements.Add(pane);
			}
		}

		return elements;
	}

	private void SetBottomFree(Element element, bool free)
	{
		if (free)
		{
			if (EdgesOf(element) is not { } now)
			{
				return; // no safe-area edges of its own: left alone
			}

			SafeAreaEdges own = _bottomKept.TryGetValue(element, out SafeAreaEdges kept) ? kept : _bottomKept[element] = now;
			SafeAreaEdges want = new(own.Left, own.Top, own.Right, SafeAreaRegions.None);
			if (!now.Equals(want))
			{
				WriteEdges(element, want);
			}
		}
		else if (_bottomKept.Remove(element, out SafeAreaEdges own))
		{
			WriteEdges(element, own);
		}
	}

	// The five MAUI types with SafeAreaEdges; null for every other element.
	private static SafeAreaEdges? EdgesOf(Element element) => element switch
	{
		ContentPage page => page.SafeAreaEdges,
		Layout layout => layout.SafeAreaEdges,
		ContentView view => view.SafeAreaEdges,
		Border border => border.SafeAreaEdges,
		ScrollView scroll => scroll.SafeAreaEdges,
		_ => null,
	};

	private static void WriteEdges(Element element, SafeAreaEdges edges)
	{
		switch (element)
		{
			case ContentPage page:
				page.SafeAreaEdges = edges;
				break;
			case Layout layout:
				layout.SafeAreaEdges = edges;
				break;
			case ContentView view:
				view.SafeAreaEdges = edges;
				break;
			case Border border:
				border.SafeAreaEdges = edges;
				break;
			case ScrollView scroll:
				scroll.SafeAreaEdges = edges;
				break;
		}
	}
}
