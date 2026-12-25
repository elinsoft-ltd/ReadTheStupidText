namespace DinoReader;

/// <summary>
/// Lets a part of the shelf's chrome run under the system's side insets (Slice 714, the outer iPhone Duo). A <see cref="Layout"/>'s default is <see cref="SafeAreaEdges.Container"/>, so once the outermost view stops
/// keeping an inset, every layout inside it that reaches into the inset would keep it again for itself (MAUI's MauiView asks each view on its own): the whole tree has to be set.
/// </summary>
internal static class ShelfEdges
{
	/// <summary>Sets <paramref name="root"/> and every layout in it edge to edge, or gives back the default to the ones this set. Values are written only when they differ.</summary>
	public static void Apply(Layout root, bool edgeToEdge)
	{
		foreach (Layout layout in ((IVisualTreeElement)root).GetVisualTreeDescendants().OfType<Layout>().ToList())
		{
			bool isEdgeToEdge = layout.SafeAreaEdges.Equals(SafeAreaEdges.None);
			if (edgeToEdge && !isEdgeToEdge)
			{
				layout.SafeAreaEdges = SafeAreaEdges.None;
			}
			else if (!edgeToEdge && isEdgeToEdge)
			{
				layout.ClearValue(Layout.SafeAreaEdgesProperty);
			}
		}
	}
}
