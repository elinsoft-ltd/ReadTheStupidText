using DinoReader.Core;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans; // Slice 601: Debug-only spans for the stall lines (a no-op in Release)

namespace DinoReader;

/// <summary>A container whose height is always its width times <see cref="HeightPerWidth"/>, decided in the
/// measure pass so the very first layout is already the right shape (no SizeChanged correction).</summary>
public class AspectRatioView : ContentView
{
	public static readonly BindableProperty HeightPerWidthProperty =
		BindableProperty.Create(nameof(HeightPerWidth), typeof(double), typeof(AspectRatioView), 4.0 / 3.0,
			propertyChanged: (b, _, _) => ((AspectRatioView)b).InvalidateMeasure());

	private double lastMeasuredWidth = -1;
	private readonly DeferredRemeasure remeasure = new();

	public double HeightPerWidth
	{
		get => (double)GetValue(HeightPerWidthProperty);
		set => SetValue(HeightPerWidthProperty, value);
	}

	protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
	{
		using var span = MainThreadSpans.Measure("AspectRatioView.Measure");
		// Slice 648: a maximum width counts while measuring (none set is infinity), or the height would belong to the wider offer.
		double width = Math.Min(double.IsFinite(widthConstraint) ? widthConstraint : UnconstrainedWidth(), MaximumWidthRequest);
		double height = HeightFor(width);
		lastMeasuredWidth = width;
		remeasure.Measured(width); // Slice 601: a measure at another width than the one asked for clears the loop guard

		// The base measure runs the platform measure (padding and content included) at the corrected size.
		base.MeasureOverride(width, height);
		return new Size(width, height);
	}

	// Slice 601: a recycled cell, or a view torn down with a posted request that never ran, starts clean.
	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		remeasure.Reset();
	}

	protected override Size ArrangeOverride(Rect bounds)
	{
		using var span = MainThreadSpans.Measure("AspectRatioView.Arrange");
		// Never clamp to the offered height (a recycled cell may carry a stale one): width x ratio always wins.
		// Slice 648 F2: the offer can be wider than the maximum (a Start view in a wide column), so the maximum counts here as it does in the measure; else the height belongs to the offer and the remeasure below never settles.
		double width = Math.Min(bounds.Width, MaximumWidthRequest);
		double height = HeightFor(width);
		// Windows only: above layout rounding, as WinUI measures 189.6 as 189 and arranges 190, and a smaller threshold looped into a layout cycle (Slice 264). Android and iOS keep 0.5 dp.
		// Slice 601: never from inside this arrange (a layout started from a layout restarted the pass once per tile; the phone's watchdog killed the app after 10 s): one posted invalidation, after the pass.
		if (remeasure.ShouldPost(width, lastMeasuredWidth, OperatingSystem.IsWindows()))
		{
			PostRemeasure();
		}

		// The base arrange sets Frame and arranges the platform view, so Width/Height/SizeChanged stay correct.
		return base.ArrangeOverride(new Rect(bounds.X, bounds.Y, bounds.Width, height));
	}

	private void PostRemeasure()
	{
		if (Dispatcher is null || !Dispatcher.Dispatch(() =>
		{
			remeasure.Posted();
			InvalidateMeasure();
		}))
		{
			remeasure.Posted(); // no dispatcher (a torn-down view): nothing waits
		}
	}

	/// <summary>Height for a total width: the padded content box keeps the ratio.</summary>
	private double HeightFor(double width) =>
		Math.Max(0, width - Padding.HorizontalThickness) * HeightPerWidth + Padding.VerticalThickness;

	/// <summary>No width limit from the parent: fall back to the content's own desired width (plus padding).</summary>
	private double UnconstrainedWidth() =>
		Content is IView content
			? content.Measure(double.PositiveInfinity, double.PositiveInfinity).Width + Padding.HorizontalThickness
			: Padding.HorizontalThickness;
}
