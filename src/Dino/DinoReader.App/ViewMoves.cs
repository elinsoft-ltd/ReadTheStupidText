namespace DinoReader;

/// <summary>
/// The one way a page moves a view it already has to another place (Slice 698 part C: a fold or unfold puts the same views in other panes). Both ends are layouts, on purpose: a layout really lets go of the native view it held, while a <c>CollectionView</c> whose Header is set to null keeps the
/// header's native view inside its list, so Android then refuses to add it anywhere else ("The specified child already has a parent"). A view that must leave a list's header stands in a host layout that never leaves the list, and moves out of that host.
/// </summary>
internal static class ViewMoves
{
	/// <summary>Takes the view out of the layout it stands in and puts it into <paramref name="target"/>, at the index (at the end without one). False, and nothing done, when it stands there already.</summary>
	internal static bool MoveInto(this Layout target, View view, int index = -1)
	{
		if (ReferenceEquals(view.Parent, target))
		{
			return false;
		}

		if (view.Parent is Layout old)
		{
			old.Children.Remove(view);
		}
		else if (view.Parent is not null)
		{
			throw new InvalidOperationException($"{view.GetType().Name} stands in a {view.Parent.GetType().Name}, which does not let go of its native view: host it in a layout.");
		}

		target.Children.Insert(index < 0 ? target.Children.Count : Math.Min(index, target.Children.Count), view);
		return true;
	}
}
