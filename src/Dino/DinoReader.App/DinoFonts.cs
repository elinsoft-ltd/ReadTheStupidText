using System.ComponentModel;
using DinoReader.Core;

namespace DinoReader;

/// <summary>Font aliases registered in <see cref="MauiProgram"/> (Dino Reader v2 mock: Fredoka for the
/// UI, Andika for reading text, Vazirmatn for Farsi/Arabic; CJK uses the system font).</summary>
public static class DinoFonts
{
	public const string Ui = "Fredoka";
	/// <summary>Fredoka at weight 500, a static instance of the variable Fredoka.ttf; only the sound pill's label uses it (Batch 50 frames 197-199).</summary>
	public const string UiMedium = "FredokaMedium";
	/// <summary>Fredoka at weight 600, a static instance of the variable Fredoka.ttf (Slice 648 D): the bold of the Store's labels and buttons. Android draws the variable Fredoka's Bold attribute as the regular weight, so the weight is in this file and the label takes no Bold attribute.</summary>
	public const string UiSemiBold = "FredokaSemiBold";
	public const string Reading = "Andika";
	public const string ReadingBold = "AndikaBold";
	public const string Persian = "Vazirmatn";

	/// <summary>The pill label's font for one piece of text: Fredoka Medium, or Vazirmatn when the text starts right to left (Fredoka has no Arabic letters).</summary>
	public static string UiMediumForText(string? text) => TextDirection.StartsRightToLeft(text) ? Persian : UiMedium;

	/// <summary>
	/// Slice 648 D: the one place a bold Fredoka label, button or span gets its weight. Text Fredoka can draw takes the SemiBold face with no Bold attribute (never both: that would thicken it twice); text with other letters (Turkish, Cyrillic,
	/// Chinese, Japanese ...) keeps Fredoka plus Bold so the system font that fills in is drawn bold; Vazirmatn text keeps its own Bold. A label or button of another family (Andika, the pill's Medium) is left alone.
	/// Safe to call again after a Text change: the face follows the text.
	/// </summary>
	public static void ApplyBold(Label label)
	{
		if (BoldStyleOf(label.FontFamily, label.Text) is not { } style)
		{
			return;
		}

		if (label.FontFamily != style.Family && !(style.Family is null && string.IsNullOrEmpty(label.FontFamily)))
		{
			SetFamily(label, Label.FontFamilyProperty, style.Family);
		}

		if (label.FontAttributes != style.Attributes)
		{
			label.FontAttributes = style.Attributes;
		}
	}

	/// <summary>The same for a button (<see cref="ApplyBold(Label)"/>).</summary>
	public static void ApplyBold(Button button)
	{
		if (BoldStyleOf(button.FontFamily, button.Text) is not { } style)
		{
			return;
		}

		if (button.FontFamily != style.Family && !(style.Family is null && string.IsNullOrEmpty(button.FontFamily)))
		{
			SetFamily(button, Button.FontFamilyProperty, style.Family);
		}

		if (button.FontAttributes != style.Attributes)
		{
			button.FontAttributes = style.Attributes;
		}
	}

	/// <summary>The same for a span of a formatted label (its family is its own, never the label's).</summary>
	public static void ApplyBold(Span span)
	{
		if (BoldStyleOf(span.FontFamily, span.Text) is not { } style)
		{
			return;
		}

		if (span.FontFamily != style.Family && !(style.Family is null && string.IsNullOrEmpty(span.FontFamily)))
		{
			SetFamily(span, Span.FontFamilyProperty, style.Family);
		}

		if (span.FontAttributes != style.Attributes)
		{
			span.FontAttributes = style.Attributes;
		}
	}

	/// <summary>Walks the views under <paramref name="root"/> (templated list items are not part of the walk; each card applies its own) and gives every bold Fredoka label, button and span its face.</summary>
	public static void ApplyBoldTree(IVisualTreeElement root)
	{
		switch (root)
		{
			case Label label:
				if (IsBold(label.FontAttributes, label.FontFamily))
				{
					ApplyBold(label);
					FollowText(label);
				}

				foreach (Span span in label.FormattedText?.Spans ?? [])
				{
					if (IsBold(span.FontAttributes, span.FontFamily))
					{
						ApplyBold(span);
						FollowText(span);
					}
				}

				break;
			case Button button when IsBold(button.FontAttributes, button.FontFamily):
				ApplyBold(button);
				FollowText(button);
				break;
		}

		foreach (IVisualTreeElement child in root.GetVisualChildren())
		{
			ApplyBoldTree(child);
		}
	}

	// Slice 648 D review: a walked bold element picks its face again whenever its Text changes (the restore message, the "Restoring..." line, bound spans), so no setter has to remember it. Removing before adding keeps one subscription however often the walk runs;
	// ApplyBold writes the family and attributes only when they differ and never touches Text, so there is no loop.
	private static void FollowText(BindableObject element)
	{
		if (element is not INotifyPropertyChanged notifier)
		{
			return;
		}

		notifier.PropertyChanged -= OnBoldTextChanged;
		notifier.PropertyChanged += OnBoldTextChanged;
	}

	private static void OnBoldTextChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName != nameof(Label.Text))
		{
			return;
		}

		switch (sender)
		{
			case Label label when IsBold(label.FontAttributes, label.FontFamily):
				ApplyBold(label);
				break;
			case Button button when IsBold(button.FontAttributes, button.FontFamily):
				ApplyBold(button);
				break;
			case Span span when IsBold(span.FontAttributes, span.FontFamily):
				ApplyBold(span);
				break;
		}
	}

	private static bool IsBold(FontAttributes attributes, string? family) => attributes.HasFlag(FontAttributes.Bold) || family == UiSemiBold;

	// The family and attributes a bold label takes for its text, or null when its family is not Fredoka's or Vazirmatn's (left alone). A null family means "clear the local value": the app style's Fredoka returns.
	private static (string? Family, FontAttributes Attributes)? BoldStyleOf(string? family, string? text)
	{
		bool persian = family == Persian;
		if (!persian && !string.IsNullOrEmpty(family) && family != Ui && family != UiSemiBold)
		{
			return null;
		}

		return UiBoldRules.FaceOf(persian, text) switch
		{
			BoldFace.SemiBold => (UiSemiBold, FontAttributes.None),
			_ => (family == UiSemiBold ? null : family, FontAttributes.Bold), // the system fallback and Vazirmatn: Bold on the family that was there
		};
	}

	private static void SetFamily(BindableObject target, BindableProperty property, string? family)
	{
		if (family is null)
		{
			target.ClearValue(property);
		}
		else
		{
			target.SetValue(property, family);
		}
	}

	/// <summary>The font a story's text is set in: Vazirmatn for Farsi and Arabic, Andika otherwise.</summary>
	public static string ReadingFor(string language) => IsRightToLeft(language) ? Persian : Reading;

	/// <summary>The font for one piece of text, from its own script (Slice 96): Vazirmatn when it starts right to left, else Andika.</summary>
	public static string ReadingForText(string? text) => TextDirection.StartsRightToLeft(text) ? Persian : Reading;

	/// <summary>Whether a story language runs right to left (Farsi, Arabic): its page mirrors and its swipe direction flips.</summary>
	public static bool IsRightToLeft(string language) => UiLanguage.IsRightToLeft(language);

	/// <summary>
	/// Sets the screens' labels and buttons in Vazirmatn when they run right to left (Farsi, Arabic), as the mock's
	/// Farsi frames do; Chinese and Japanese use the system font. Called once, before any page is built.
	/// </summary>
	public static void UseForRightToLeftUi(ResourceDictionary resources)
	{
		foreach (Style style in resources.Values.OfType<Style>())
		{
			foreach (Setter setter in style.Setters.Where(s => s.Property == Label.FontFamilyProperty || s.Property == Button.FontFamilyProperty))
			{
				setter.Value = Persian;
			}
		}
	}
}
