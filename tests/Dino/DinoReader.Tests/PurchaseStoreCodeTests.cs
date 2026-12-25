using System.Text.RegularExpressions;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 565: the number a failed price query's store error becomes on the <c>store:billing_error</c> row, per platform, and the sink that carries it.</summary>
public class PurchaseStoreCodeTests
{
    [Theory]
    [InlineData(3, 3)] // BILLING_UNAVAILABLE
    [InlineData(2, 2)] // SERVICE_UNAVAILABLE
    [InlineData(6, 6)] // ERROR
    [InlineData(0, 0)]
    [InlineData(-1, 101)] // SERVICE_DISCONNECTED never reads as "none"
    [InlineData(-2, 102)]
    [InlineData(-3, 103)]
    [InlineData(null, StoreCodes.None)]
    public void Android_sends_the_Play_response_code_and_keeps_its_negative_codes_apart_from_none(int? play, int expected)
    {
        Assert.Equal(expected, StoreCodes.OfPlay(play));
    }

    [Theory]
    [InlineData("StoreKit.StoreKitError:3", 3)]
    [InlineData("SKErrorDomain:2", 2)]
    [InlineData("Foundation.NSURLErrorDomain:-1009", 101009)] // offline stays apart from "none"
    [InlineData("Foundation.NSURLErrorDomain:-1001", 101001)]
    [InlineData("timeout", StoreCodes.None)]
    [InlineData("none", StoreCodes.None)]
    [InlineData("unsupported", StoreCodes.None)]
    [InlineData("domain:", StoreCodes.None)]
    [InlineData(null, StoreCodes.None)] // no answer at all: a timeout
    public void Ios_sends_the_code_after_the_domain(string? error, int expected)
    {
        Assert.Equal(expected, StoreCodes.OfStoreKitError(error));
    }

    [Fact]
    public void Windows_sends_the_low_16_bits_of_the_HRESULT_and_none_for_no_error()
    {
        Assert.Equal(0x6107, StoreCodes.OfHResult(StoreCauses.NotAssociatedHResult));
        Assert.Equal(0x0005, StoreCodes.OfHResult(unchecked((int)0x80070005)));
        Assert.Equal(StoreCodes.None, StoreCodes.OfHResult(0));
    }

    [Fact]
    public void Every_wire_code_is_inside_the_range_the_Worker_keeps()
    {
        int[] wires = [StoreCodes.OfPlay(-3), StoreCodes.OfPlay(16), StoreCodes.OfStoreKitError("a:99999"), StoreCodes.OfHResult(unchecked((int)0xFFFFFFFF))];
        Assert.All(wires, wire => Assert.InRange(wire, 0, 1_000_000));
    }

    [Fact]
    public void A_billing_error_with_another_store_code_is_a_new_problem()
    {
        string first = StoreCodes.ProblemKey(FallbackReason.BillingError, 0, 101);
        Assert.NotEqual(first, StoreCodes.ProblemKey(FallbackReason.BillingError, 0, 3));
        Assert.NotEqual(first, StoreCodes.ProblemKey(FallbackReason.BillingError, 0, null));
        Assert.Equal(first, StoreCodes.ProblemKey(FallbackReason.BillingError, 0, 101));
        Assert.Equal(StoreCodes.ProblemKey(FallbackReason.PricesMissing, 2, 5), StoreCodes.ProblemKey(FallbackReason.PricesMissing, 2, null)); // only billing_error keys on the code
        Assert.Equal(string.Empty, StoreCodes.ProblemKey(null, 0, 3));
    }

    [Fact]
    public void The_session_total_row_gets_the_latest_real_code_even_when_the_first_had_none()
    {
        var memory = new FallbackCodeMemory();
        memory.Note(FallbackArea.Store, FallbackReason.BillingError, "en", null); // first: a timeout, no code
        Assert.Null(memory.Latest(FallbackArea.Store, FallbackReason.BillingError, "en"));
        memory.Note(FallbackArea.Store, FallbackReason.BillingError, "en", 3);
        Assert.Equal(3, memory.Latest(FallbackArea.Store, FallbackReason.BillingError, "en"));
        memory.Note(FallbackArea.Store, FallbackReason.BillingError, "en", null); // a later no-code report is the latest: the old code is dropped
        Assert.Null(memory.Latest(FallbackArea.Store, FallbackReason.BillingError, "en"));
        memory.Note(FallbackArea.Store, FallbackReason.BillingError, "en", 3);
        memory.Note(FallbackArea.Store, FallbackReason.PricesMissing, "en", 7);
        Assert.Null(memory.Latest(FallbackArea.Store, FallbackReason.PricesMissing, "en"));
    }

    [Fact]
    public void A_taken_code_is_forgotten_so_a_later_row_without_a_new_code_carries_none()
    {
        var memory = new FallbackCodeMemory();
        memory.Note(FallbackArea.Store, FallbackReason.BillingError, "en", 3);
        Assert.Equal(3, memory.Take(FallbackArea.Store, FallbackReason.BillingError, "en"));
        Assert.Null(memory.Take(FallbackArea.Store, FallbackReason.BillingError, "en"));
        Assert.Null(memory.Latest(FallbackArea.Store, FallbackReason.BillingError, "en"));
    }

    [Fact]
    public void An_unreachable_read_the_store_refused_is_a_billing_error_and_any_other_keeps_its_reason()
    {
        Assert.Equal(FallbackReason.BillingError, StoreCodes.UnreachableReason(true, FallbackReason.StoreFailed));
        Assert.Equal(FallbackReason.StoreFailed, StoreCodes.UnreachableReason(false, FallbackReason.StoreFailed));
    }

    [Fact]
    public void Only_a_store_billing_error_carries_a_code()
    {
        Assert.True(StoreCodes.Carries(FallbackArea.Store, FallbackReason.BillingError));
        Assert.False(StoreCodes.Carries(FallbackArea.Store, FallbackReason.PricesMissing));
        Assert.False(StoreCodes.Carries(FallbackArea.Speech, FallbackReason.BillingError));
        Assert.Equal("store:billing_error", FallbackArea.Store + ":" + FallbackReason.BillingError);
    }

    [Fact]
    public void A_real_code_goes_to_a_code_sink_and_anything_else_is_a_plain_report()
    {
        var codedSink = new CodeSink();
        IFallbackSink coded = codedSink; // the extension is what BookPurchases calls
        coded.ReportCode(FallbackArea.Store, FallbackReason.BillingError, 3);
        coded.ReportCode(FallbackArea.Store, FallbackReason.BillingError, StoreCodes.None);
        coded.ReportCode(FallbackArea.Store, FallbackReason.BillingError, null);
        Assert.Equal(["code:3", "plain", "plain"], codedSink.Calls);

        var plain = new PlainSink();
        ((IFallbackSink)plain).ReportCode(FallbackArea.Store, FallbackReason.BillingError, 3);
        Assert.Equal(1, plain.Reports); // a sink that carries no code still gets the fallback
    }

    [Fact]
    public void The_Worker_names_the_same_detail_the_app_sends()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        string list = Regex.Match(source, @"FALLBACK_STORE_CODE_DETAILS = \[(?<names>[^\]]*)\]").Groups["names"].Value;
        string[] named = [.. Regex.Matches(list, "\"([a-z_:]+)\"").Select(m => m.Groups[1].Value)];
        Assert.Equal([$"{FallbackArea.Store}:{FallbackReason.BillingError}", $"{FallbackArea.Store}:{FallbackReason.AcknowledgeFailed}"], named);
        Assert.All(named, detail => Assert.True(StoreCodes.Carries(detail.Split(':')[0], detail.Split(':')[1]), detail));
        Assert.Contains($"\"{FallbackReason.AcknowledgeFailed}\"", source);
    }

    [Fact]
    public void An_acknowledge_the_store_refused_is_the_acknowledge_failed_fallback_with_its_code()
    {
        var sink = new CodeSink();

        AcknowledgeFallback.Report(sink, StoreCodes.OfPlay(-1));

        Assert.Equal(["code:101"], sink.Calls);
        Assert.True(StoreCodes.Carries(FallbackArea.Store, FallbackReason.AcknowledgeFailed));
        Assert.False(StoreCodes.Carries(FallbackArea.Speech, FallbackReason.AcknowledgeFailed));
    }

    [Fact]
    public void A_failed_purchase_always_has_a_number_the_Worker_keeps()
    {
        Assert.Equal(6, StoreCodes.OfFailedPurchase(6));
        Assert.Equal(StoreCodes.PurchaseNoCode, StoreCodes.OfFailedPurchase(null));
        Assert.Equal(StoreCodes.PurchaseNoCode, StoreCodes.OfFailedPurchase(StoreCodes.None));
        Assert.Equal(StoreCodes.PurchaseNoCode, StoreCodes.OfFailedPurchase(StoreCodes.Max + 1));
        Assert.Equal(0x6107, StoreCodes.OfWindowsPurchase(4, StoreCauses.NotAssociatedHResult));
        Assert.Equal(300_004, StoreCodes.OfWindowsPurchase(4, 0));
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new InvalidOperationException("repo root not found");
    }

    private sealed class CodeSink : IFallbackCodeSink
    {
        public List<string> Calls { get; } = [];

        public void Report(string area, string reason, string? language = null) => Calls.Add("plain");

        public void ReportCode(string area, string reason, int storeCode) => Calls.Add($"code:{storeCode}");
    }

    private sealed class PlainSink : IFallbackSink
    {
        public int Reports { get; private set; }

        public void Report(string area, string reason, string? language = null) => Reports++;
    }
}
