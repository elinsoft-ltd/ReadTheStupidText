using System.ComponentModel;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader;

/// <summary>Font aliases registered in <see cref="MauiProgram"/> (Dino Reader v2 mock: Fredoka for the
/// UI, Andika for reading text, Vazirmatn for Farsi/Arabic, Noto Sans KR for Korean, Noto Sans Devanagari for Hindi; other CJK uses the system font).</summary>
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
	/// <summary>Vazirmatn at weight 800, a static fontTools instance of the variable Vazirmatn.ttf (Slice 750 S): the bold of Farsi and Arabic text. With the Bold attribute Android only thickens the regular face, to about weight 600, plainly lighter than Fredoka SemiBold, so the weight is in this file and the text takes no Bold attribute.</summary>
	public const string PersianExtraBold = "VazirmatnExtraBold";

	/// <summary>Noto Sans KR (Slice 664 D1): Fredoka and Andika have no Hangul, and the system font differs from phone to phone.</summary>
	public const string Korean = "NotoSansKR";

	/// <summary>Noto Sans Devanagari (Slice 664 G1): Fredoka and Andika have no Devanagari, and the system font differs from phone to phone.</summary>
	public const string Hindi = "NotoSansDevanagari";

	/// <summary>The font for one piece of text by its own script: Vazirmatn when it starts right to left, Noto Sans KR when it holds Hangul, Noto Sans Devanagari when it holds Hindi, else <paramref name="latin"/>.</summary>
	public static string ForText(string? text, string latin) => DinoReader.Core.TextDirection.StartsRightToLeft(text) ? Persian : Hangul.Contains(text) ? Korean : Devanagari.Contains(text) ? Hindi : latin;

	/// <summary>Whether <paramref name="family"/> is a bundled Noto: one Regular file, so a bold text takes the Bold attribute (Andika and Fredoka have a file for it).</summary>
	public static bool IsNoto(string? family) => family is Korean or Hindi;

	/// <summary>The pill label's font for one piece of text: Fredoka Medium, or the script's own font (<see cref="ForText"/>).</summary>
	public static string UiMediumForText(string? text) => ForText(text, UiMedium);

	/// <summary>
	/// Slice 648 D: the one place a bold Fredoka label, button or span gets its weight. Text Fredoka can draw takes the SemiBold face with no Bold attribute (never both: that would thicken it twice); text with other letters (Turkish, Cyrillic,
	/// Chinese, Japanese ...) keeps Fredoka plus Bold so the system font that fills in is drawn bold; Vazirmatn text takes the Vazirmatn ExtraBold face with no Bold attribute; Noto keeps its Bold attribute. A label or button of another family (Andika, the pill's Medium) is left alone.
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

	private static bool IsBold(FontAttributes attributes, string? family) => attributes.HasFlag(FontAttributes.Bold) || family is UiSemiBold or PersianExtraBold;

	// The family and attributes a bold label takes for its text, or null when its family is not Fredoka's, Vazirmatn's or Noto's (left alone). A null family means "clear the local value": the app style's Fredoka returns.
	private static (string? Family, FontAttributes Attributes)? BoldStyleOf(string? family, string? text)
	{
		bool persian = family is Persian or PersianExtraBold;
		bool noto = IsNoto(family);
		if (!persian && !noto && !string.IsNullOrEmpty(family) && family != Ui && family != UiSemiBold)
		{
			return null;
		}

		// A Vazirmatn or Noto label whose words are in another of these scripts takes that script's font (Farsi to Korean, Hindi to Farsi, and back); Latin words keep the family there.
		string? target = family;
		if (persian || noto)
		{
			string own = ForText(text, string.Empty);
			target = own.Length > 0 ? own : family;
		}

		return UiBoldRules.FaceOf(target is Persian or PersianExtraBold, IsNoto(target), text) switch
		{
			BoldFace.SemiBold => (UiSemiBold, FontAttributes.None),
			BoldFace.PersianExtraBold => (PersianExtraBold, FontAttributes.None), // Vazirmatn's weight is in the file: never the Bold attribute too
			_ => (target == UiSemiBold ? null : target, FontAttributes.Bold), // the system fallback, a Noto, or a Fredoka label with right-to-left words (today's look: Fredoka plus Bold)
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

	/// <summary>The font a story's text is set in: Vazirmatn for Farsi and Arabic, Noto Sans KR for Korean, Noto Sans Devanagari for Hindi, Andika otherwise.</summary>
	public static string ReadingFor(string language) => ForLanguage(language) ?? Reading;

	/// <summary>The bundled font of a language whose script Fredoka and Andika lack (Farsi, Arabic, Korean, Hindi), else null.</summary>
	public static string? ForLanguage(string language) => IsRightToLeft(language) ? Persian : IsKorean(language) ? Korean : IsHindi(language) ? Hindi : null;

	/// <summary>The font for one piece of text, from its own script (Slice 96, <see cref="ForText"/>), else Andika.</summary>
	public static string ReadingForText(string? text) => ForText(text, Reading);

	/// <summary>Whether a language code or culture name is Korean.</summary>
	public static bool IsKorean(string language) => UiLanguage.Resolve(language) == AppLanguages.Code(AppLanguage.Korean);

	/// <summary>Whether a language code or culture name is Hindi.</summary>
	public static bool IsHindi(string language) => UiLanguage.Resolve(language) == AppLanguages.Code(AppLanguage.Hindi);

	/// <summary>Whether a story language runs right to left (Farsi, Arabic): its page mirrors and its swipe direction flips.</summary>
	public static bool IsRightToLeft(string language) => UiLanguage.IsRightToLeft(language);

	// Each shared style's own font, kept the first time it is replaced, so a change of app language gives it back.
	private static readonly Dictionary<Setter, object?> StyleFonts = [];

	/// <summary>
	/// Sets the screens' labels and buttons in the app language's own font (Vazirmatn for Farsi and Arabic, as the mock's
	/// Farsi frames do; Noto Sans KR for Korean, Noto Sans Devanagari for Hindi); null puts the styles' own fonts back. Chinese and Japanese use the system font.
	/// Called before the pages of that language are built.
	/// </summary>
	public static void UseForUi(ResourceDictionary resources, string? family)
	{
		foreach (Style style in resources.Values.OfType<Style>())
		{
			foreach (Setter setter in style.Setters.Where(s => s.Property == Label.FontFamilyProperty || s.Property == Button.FontFamilyProperty))
			{
				StyleFonts.TryAdd(setter, setter.Value);
				setter.Value = family ?? StyleFonts[setter];
			}
		}
	}
}
