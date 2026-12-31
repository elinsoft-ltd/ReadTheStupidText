using System.Globalization;
using System.Text;

namespace DinoReader.Core;

/// <summary>Slice 777 part A: one book as the "bought one by one" line sees it: its price today as the store gave it (null when the store gave none) and whether it can be bought alone (free books and Plus only books cannot).</summary>
public sealed record PlusShelfBook(BookPrice? Price, bool BoughtAlone);

/// <summary>
/// Slice 777 part A: the worked-out lines of the Dino Plus page. Every field is null when its line hides. <see cref="SavePercent"/> is the year against twelve months, rounded down;
/// <see cref="YearlyPerMonth"/> is the year divided by 12 rounded to the currency's smallest unit and written as the store writes prices; <see cref="BooksCount"/> and <see cref="BooksTotal"/> are the books bought one by one.
/// </summary>
public sealed record PlusOfferLines(int? SavePercent, string? YearlyPerMonth, int? BooksCount, string? BooksTotal);

/// <summary>
/// Slice 777 part A: pure, no MAUI, no clock, no store call. Prices, savings and totals are worked out from what the store said (<see cref="BookPrice"/>): never a price typed in. A line hides when a price or its number is missing,
/// when currencies differ, or when the comparison is not a saving.
/// </summary>
public static class PlusOffer
{
    private const decimal Hundred = 100m;
    private const decimal MonthsInYear = 12m;
    private static readonly HashSet<string> NoDecimals = new(StringComparer.Ordinal) { "BIF", "CLP", "DJF", "GNF", "ISK", "JPY", "KMF", "KRW", "PYG", "RWF", "UGX", "UYI", "VND", "VUV", "XAF", "XOF", "XPF" };
    private static readonly HashSet<string> ThreeDecimals = new(StringComparer.Ordinal) { "BHD", "IQD", "JOD", "KWD", "LYD", "OMR", "TND" };

    public static PlusOfferLines Of(BookPrice? yearly, BookPrice? monthly, IEnumerable<PlusShelfBook> books)
    {
        if (!Usable(yearly))
        {
            return new PlusOfferLines(null, null, null, null);
        }

        int? percent = SaveOf(yearly!, monthly);
        string? each = percent is null ? null : PerMonth(yearly!);
        (int? count, string? total) = OneByOne(yearly!, books);
        return new PlusOfferLines(percent, each, count, total);
    }

    /// <summary>The year against twelve months in whole percent, rounded down; null for a missing price, other currencies or a year that is not cheaper.</summary>
    public static int? SaveOf(BookPrice yearly, BookPrice? monthly)
    {
        if (!Usable(yearly) || !Usable(monthly) || !SameCurrency(yearly, monthly!) || monthly!.Amount <= 0)
        {
            return null;
        }

        int percent = (int)Math.Floor(Hundred - (yearly.Amount!.Value * Hundred / (MonthsInYear * monthly.Amount!.Value)));
        return percent > 0 ? percent : null;
    }

    /// <summary>The smallest unit's digits of a currency (0 for yen, 3 for the dinar family, else 2).</summary>
    public static int DecimalsOf(string currency) => NoDecimals.Contains(currency.ToUpperInvariant()) ? 0 : ThreeDecimals.Contains(currency.ToUpperInvariant()) ? 3 : 2;

    private static string? PerMonth(BookPrice yearly)
    {
        decimal each = Math.Round(yearly.Amount!.Value / MonthsInYear, DecimalsOf(yearly.Currency!), MidpointRounding.AwayFromZero);
        return Written(yearly, each);
    }

    private static (int? Count, string? Total) OneByOne(BookPrice yearly, IEnumerable<PlusShelfBook> books)
    {
        decimal sum = 0;
        int count = 0;
        foreach (PlusShelfBook book in books.Where(b => b.BoughtAlone))
        {
            if (!Usable(book.Price) || !SameCurrency(yearly, book.Price!))
            {
                return (null, null); // one book's price missing or in another currency: the total would be wrong
            }

            sum += book.Price!.Amount!.Value;
            count++;
        }

        return count > 0 && sum > yearly.Amount!.Value ? (count, Written(yearly, sum)) : (null, null);
    }

    private static bool Usable(BookPrice? price) => price is { Amount: > 0, Currency.Length: > 0 } && BookAccess.HasPrice(price.Shown);

    private static bool SameCurrency(BookPrice a, BookPrice b) => string.Equals(a.Currency, b.Currency, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <paramref name="amount"/> written the way <paramref name="style"/>'s shown price is written: the number in it is replaced by the new one with the same decimal mark, grouping mark and digits, the currency's own count of decimals, everything around it kept.
    /// Null when the shown text's number cannot be matched to the store's amount (then the line hides rather than guess).
    /// </summary>
    public static string? Written(BookPrice style, decimal amount)
    {
        string shown = style.Shown;
        int start = shown.IndexOf(shown.FirstOrDefault(char.IsDigit));
        if (start < 0 || !char.IsDigit(shown[start]))
        {
            return null;
        }

        int end = start;
        while (end + 1 < shown.Length && (char.IsDigit(shown[end + 1]) || (IsMark(shown[end + 1]) && end + 2 < shown.Length && char.IsDigit(shown[end + 2]))))
        {
            end++;
        }

        string run = shown[start..(end + 1)];
        if (MarksOf(run, style.Amount!.Value) is not { } marks)
        {
            return null;
        }

        string number = Format(amount, DecimalsOf(style.Currency!), marks.Decimal, marks.Group, (char)(shown[start] - (int)char.GetNumericValue(shown[start])));
        return string.Concat(shown.AsSpan(0, start), number, shown.AsSpan(end + 1));
    }

    private static bool IsMark(char c) => c is '.' or ',' or '٫' or '٬' or ' ' or '\u00A0' or '\u202F' or '\'';

    // Finds which marks are decimal and which group by trying each reading against the store's own amount.
    private static Marks? MarksOf(string run, decimal amount)
    {
        string digits = new([.. run.Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : c)]);
        char[] found = [.. digits.Where(IsMark).Distinct()];
        List<char?> candidates = [.. found.Select(m => (char?)m), null]; // each mark as the decimal one, then none
        foreach (char? decimalMark in candidates)
        {
            char[] groups = [.. found.Where(m => m != decimalMark)];
            if (groups.Length > 1)
            {
                continue; // two different grouping marks cannot both be right
            }

            string plain = digits;
            foreach (char g in groups)
            {
                plain = plain.Replace(g.ToString(), string.Empty);
            }

            if (decimalMark is { } d)
            {
                plain = plain.Replace(d, '.');
            }

            if (decimal.TryParse(plain, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value) && value == amount)
            {
                return new Marks(decimalMark, groups.Length == 1 ? groups[0] : null);
            }
        }

        return null;
    }

    private readonly record struct Marks(char? Decimal, char? Group);

    private static string Format(decimal amount, int decimals, char? decimalMark, char? groupMark, char zero)
    {
        string plain = amount.ToString("F" + decimals, CultureInfo.InvariantCulture);
        string[] parts = plain.Split('.');
        string whole = parts[0];
        if (groupMark is { } g && whole.Length > 3)
        {
            var grouped = new StringBuilder();
            for (int i = 0; i < whole.Length; i++)
            {
                if (i > 0 && (whole.Length - i) % 3 == 0)
                {
                    grouped.Append(g);
                }

                grouped.Append(whole[i]);
            }

            whole = grouped.ToString();
        }

        char mark = decimalMark ?? (groupMark == '.' ? ',' : '.'); // a price shown without decimals must never get its grouping mark twice ("Rp 129.000")
        string text = decimals > 0 ? whole + mark + parts[1] : whole;
        return zero == '0' ? text : new string([.. text.Select(c => c is >= '0' and <= '9' ? (char)(zero + (c - '0')) : c)]);
    }
}

/// <summary>Slice 777 part A: which cover stands in which tile of the Dino Plus page. Covers load a few at a time and in any order, so a cover already shown keeps its tile and a new one takes the first empty tile.</summary>
public static class PlusCoverTiles
{
    /// <summary>One entry per tile of <paramref name="shown"/>: its cover while that is still <paramref name="available"/>, else the next cover not shown yet, else null.</summary>
    public static IReadOnlyList<T?> Placed<T>(IReadOnlyList<T?> shown, IEnumerable<T> available)
        where T : class
    {
        List<T> covers = [.. available.Distinct()];
        T?[] kept = [.. shown.Select(cover => cover is not null && covers.Contains(cover) ? cover : null)];
        var waiting = new Queue<T>(covers.Where(cover => !kept.Contains(cover)));
        return [.. kept.Select(cover => cover ?? (waiting.TryDequeue(out T? next) ? next : null))];
    }
}

/// <summary>Slice 777 part A: a number beside the Dino Plus page's own words, in the digits those words are written with: Farsi writes «۷ روز», so a count there is «۲»; Arabic writes "7", so it stays "2".</summary>
public static class PlusDigits
{
    /// <summary><paramref name="number"/> in the language's ten <paramref name="digits"/> when <paramref name="pageWords"/> (a text of the page that holds a number) uses them, else in 0-9.</summary>
    public static string Shown(int number, string digits, string pageWords)
    {
        string latin = number.ToString(CultureInfo.InvariantCulture);
        return pageWords.Any(digits.Contains) ? NativeDigits.Shown(latin, digits) : latin;
    }
}

/// <summary>Slice 777 part A: a line of words the Dino Plus page can say about money and time; the app turns each into its text. There is no reminder line: part B puts the day-5 reminder between <see cref="TodayEveryBookFree"/> and <see cref="InSevenDaysFirstPayment"/> when it exists.</summary>
public enum PlusLine
{
    TodayEveryBookFree,
    TodayFirstPayment,
    InSevenDaysFirstPayment,
    TrialThenPrice,
    RenewsYearly,
    RenewsMonthly,
    CancelBeforeTrialEnds,
    CancelAnyTime,
}

/// <summary>Slice 777 part A: which lines the page says for the plan picked (<see cref="DinoPlusPagePlan.TrialForLines"/>). A trial is told only when the store said a clear yes; without it no line names a trial, and with no answer no line says when the first payment is.</summary>
public static class PlusPageLines
{
    /// <summary>The page's lines for the picked plan, in reading order; while no plan is picked only how to cancel (nothing can be bought, so no first payment is told).</summary>
    public static IReadOnlyList<PlusLine> Of(DinoPlusPlan? selected, bool? trial)
    {
        if (selected is not { } plan)
        {
            return [PlusLine.CancelAnyTime]; // how to cancel is told in every state
        }

        PlusLine renews = plan == DinoPlusPlan.Yearly ? PlusLine.RenewsYearly : PlusLine.RenewsMonthly;
        return trial switch
        {
            true => [PlusLine.TodayEveryBookFree, PlusLine.InSevenDaysFirstPayment, PlusLine.TrialThenPrice, renews, PlusLine.CancelBeforeTrialEnds],
            false => [PlusLine.TodayFirstPayment, renews, PlusLine.CancelAnyTime],
            null => [renews, PlusLine.CancelAnyTime], // no answer: the person may still get a trial, so no first payment is told
        };
    }

    /// <summary>Slice 777: the detail of <c>dino_plus_plan</c> for a press on <paramref name="pressed"/> while <paramref name="shown"/> is selected: only a hand pick that changes the plan counts (the first, automatic selection never does); null otherwise.</summary>
    public static string? PlanPickedDetail(DinoPlusPlan? shown, DinoPlusPlan pressed) => DinoPlusPage.ChangesPlan(shown, pressed) ? StoreUsage.PlanDetailOf(pressed) : null;

    /// <summary>Slice 777: the detail of <c>dino_plus_left</c> when the page closes: the plan selected, once per visit, and never after a purchase or with no plan selected.</summary>
    public static string? LeftDetail(DinoPlusPlan? selected, bool bought) => selected is { } plan && !bought ? StoreUsage.PlanDetailOf(plan) : null;
}
