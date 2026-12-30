using System.Runtime.CompilerServices;

namespace DinoReader;

/// <summary>
/// Lets a part of the shelf's chrome run under the system's side insets (Slice 714, the outer iPhone Duo). A <see cref="Layout"/>'s default is <see cref="SafeAreaEdges.Container"/>, so once the outermost view stops
/// keeping an inset, every layout inside it that reaches into the inset would keep it again for itself (MAUI's MauiView asks each view on its own): the whole tree has to be set.
/// </summary>
internal static class ShelfEdges
{
	// Slice 750 S2: the layouts this class set to None, so giving back clears only those and never a layout that was None by its own XAML. Weak: a recycled tile's layouts go with the tile.
	private static readonly ConditionalWeakTable<Layout, object> SetHere = new();
	private static readonly object Mark = new();

	/// <summary>Sets <paramref name="root"/> and every layout in it edge to edge, or gives back the default to the ones this set. Values are written only when they differ.</summary>
	public static void Apply(Layout root, bool edgeToEdge)
	{
		foreach (Layout layout in ((IVisualTreeElement)root).GetVisualTreeDescendants().OfType<Layout>().ToList())
		{
			bool isEdgeToEdge = layout.SafeAreaEdges.Equals(SafeAreaEdges.None);
			if (edgeToEdge && !isEdgeToEdge)
			{
				layout.SafeAreaEdges = SafeAreaEdges.None;
				SetHere.AddOrUpdate(layout, Mark);
			}
			else if (!edgeToEdge && SetHere.Remove(layout))
			{
				layout.ClearValue(Layout.SafeAreaEdgesProperty);
			}
		}
	}
}
