namespace DinoReader;

// Slice 757 item 1 (boards duo_O1, O2, O6): on an open foldable the picture pane runs to the bottom screen edge, while the step side (the foot with its buttons, over the scrolling lists) still clears the home indicator and Android's navigation bar.
// The pages and every layout between them and the shell keep a Container inset on all edges, and each layout asks for its own (ShelfEdges): so while paired, the bottom edge is freed on the page, the layouts above the shell, the shell and the picture pane;
// the foot host keeps its default, so it keeps the inset for itself. Unpaired shapes get back exactly what each one had. Side and top edges are not touched.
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

	// The shell, what stands above it up to its page, and the picture pane with all it holds.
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

		if (paired)
		{
			Layout? pane = RightIsPicture ? _rightHost : _logo;
			if (pane is not null)
			{
				elements.AddRange(((IVisualTreeElement)pane).GetVisualTreeDescendants().OfType<Layout>());
				elements.Add(pane);
			}
		}

		return elements;
	}

	private void SetBottomFree(Element element, bool free)
	{
		if (free)
		{
			SafeAreaEdges own = _bottomKept.TryGetValue(element, out SafeAreaEdges kept) ? kept : _bottomKept[element] = EdgesOf(element);
			SafeAreaEdges want = new(own.Left, own.Top, own.Right, SafeAreaRegions.None);
			if (!EdgesOf(element).Equals(want))
			{
				WriteEdges(element, want);
			}
		}
		else if (_bottomKept.Remove(element, out SafeAreaEdges own))
		{
			WriteEdges(element, own);
		}
	}

	private static SafeAreaEdges EdgesOf(Element element) => element switch
	{
		Page page => page.SafeAreaEdges,
		Layout layout => layout.SafeAreaEdges,
		_ => SafeAreaEdges.None,
	};

	private static void WriteEdges(Element element, SafeAreaEdges edges)
	{
		if (element is Page page)
		{
			page.SafeAreaEdges = edges;
		}
		else if (element is Layout layout)
		{
			layout.SafeAreaEdges = edges;
		}
	}
}
