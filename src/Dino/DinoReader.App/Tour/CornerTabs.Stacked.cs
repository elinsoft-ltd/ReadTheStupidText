using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

// Slice 701 part E (boards duo_T1 to duo_T5): the menu as the tour's narrow rail on an open foldable: each item its icon over its word, the lock an item at the foot with no line over it and no countdown under it.
// The items, their buttons and their AutomationIds are the bar's and the rail's own, so the tour rings the same views.
internal sealed partial class CornerTabs
{
	private const double StackedLabelSpare = 1; // glyph widths do not scale exactly
	private const int StackedIconRow = 1;
	private const int StackedLabelRow = 2;
	private const int StackedRows = 4;

	private void RebuildStackedRail()
	{
		_tip = null; // the title's chip counts down; the rail has no room for the words
		_lockHint = null;
		RowSpacing = _sizes.RailGap;
		RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)];
		for (int i = 0; i < TabCount; i++)
		{
			DetachRoot(i);
			var icon = new IconView { Kind = Icons[i], Size = _sizes.TabIcon, StrokeWidth = 2.2, HorizontalOptions = LayoutOptions.Center };
			BuildStackedItem(i, NameOf(Tabs[i]), icon, NewStackedLabel(NameOf(Tabs[i])), _sizes.TabHeight);
			this.Add(_roots[i], 0, i);
		}

		DetachRoot(LockIndex);
		BuildStackedLock();
		this.Add(_roots[LockIndex], 0, LockIndex + 1);
	}

	private Label NewStackedLabel(string name) => new()
	{
		Text = name,
		FontSize = _sizes.TabLabelSize,
		FontAttributes = FontAttributes.Bold,
		HorizontalTextAlignment = TextAlignment.Center,
		LineHeight = CornerLayout.TabLabelLineHeight,
		LineBreakMode = LineBreakMode.TailTruncation,
		MaxLines = 1,
	};

	private void BuildStackedLock()
	{
		_lockGlyph = new LockGlyph(open: false, DinoTokens.Get(DinoTokens.Ink), RailLockGlyphSize);
		_lockLabel = NewStackedLabel(AppResources.Lock_Locked);
		_lockBox = new Border { StrokeThickness = 0, BackgroundColor = Colors.Transparent, StrokeShape = new RoundRectangle { CornerRadius = 15 }, HorizontalOptions = LayoutOptions.Center, Content = GlyphWithRing(_lockGlyph) };
		BuildStackedItem(LockIndex, AppResources.Lock_Locked, _lockBox, _lockLabel, _sizes.RailLockHeight);
	}

	// The icon and the word in the middle of the item, the button over all of it.
	private void BuildStackedItem(int i, string name, View icon, Label label, double height)
	{
		Border root = _roots[i];
		root.GestureRecognizers.Clear();
		_hits[i].Text = name;
		var item = new Grid { RowSpacing = _sizes.TabIconGap, RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
		item.Add(icon, 0, StackedIconRow);
		item.Add(label, 0, StackedLabelRow);
		item.Add(_hits[i], 0, 0);
		SetRowSpan((BindableObject)_hits[i], StackedRows);
		root.Content = item;
		root.HeightRequest = height;
		root.MinimumHeightRequest = -1;
		root.StrokeShape = new RoundRectangle { CornerRadius = _sizes.TabRadius };
		root.Padding = new Thickness(0);
	}

	private void RestyleStacked(int i, bool selected)
	{
		_roots[i].BackgroundColor = selected ? DinoTokens.Get(DinoTokens.BrandTint) : Colors.Transparent;
		Color ink = DinoTokens.Get(selected ? DinoTokens.Brand : DinoTokens.Body);
		var item = (Grid)_roots[i].Content!;
		((IconView)item.Children[0]).Color = ink;
		((Label)item.Children[1]).TextColor = ink;
		FitStackedLabel(i);
	}

	// A word wider than the item shrinks to fit on its one line, as the bar's do (FitBarLabel); one that fits keeps the board's size.
	private void FitStackedLabel(int i)
	{
		double room = _roots[i].Width;
		if (room <= 0 || _roots[i].Content is not Grid item || item.Children.Count < 2 || item.Children[1] is not Label label)
		{
			return;
		}

		label.FontSize = _sizes.TabLabelSize;
		double natural = label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
		if (natural > room)
		{
			label.FontSize = Math.Floor(_sizes.TabLabelSize * (room - StackedLabelSpare) / natural * 10) / 10;
		}
	}
}
