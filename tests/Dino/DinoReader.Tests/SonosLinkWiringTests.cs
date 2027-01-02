using System.Text.RegularExpressions;
using System.Xml.Linq;
using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 766: the app files that use MAUI and Android types are not linked into this project, so their wiring is pinned by reading the source.
public sealed partial class SonosLinkWiringTests
{
    private static string App(params string[] path) =>
        File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])).ReplaceLineEndings("\n");

    private static string MainActivity() => App("Platforms", "Android", "MainActivity.cs");

    // The method's text from its signature to its closing brace (braces in strings are balanced in these methods).
    private static string Body(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"no method '{signature}'");
        int depth = 0;
        for (int i = source.IndexOf('{', start); i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[start..(i + 1)];
            }
        }

        throw new InvalidOperationException($"'{signature}' has no closing brace");
    }

    private static void AssertInOrder(string text, string first, string then)
    {
        int at = text.IndexOf(first, StringComparison.Ordinal);
        Assert.True(at >= 0, $"no '{first}'");
        Assert.True(text.IndexOf(then, at + first.Length, StringComparison.Ordinal) >= 0, $"no '{then}' after '{first}'");
    }

    [Fact]
    public void A_code_goes_to_the_handler_attached_last_and_an_ending_window_detaches_only_its_own()
    {
        var slot = new SonosLinkSlot();
        List<string> first = [], second = [];
        Action<string> openFirst = first.Add, openSecond = second.Add;

        slot.Attach(openFirst);
        slot.Attach(openSecond); // Sonos starts a second window over the app's own
        slot.Offer("a");
        slot.Detach(openFirst); // the hidden window ending must not remove the newer one
        slot.Offer("b");

        Assert.Empty(first);
        Assert.Equal(["a", "b"], second);
    }

    [Fact]
    public void A_code_with_no_handler_waits_and_is_handed_over_once()
    {
        var slot = new SonosLinkSlot();
        List<string> opened = [];
        Action<string> open = opened.Add;
        slot.Attach(open);
        slot.Detach(open);

        slot.Offer("a");
        Assert.Empty(opened);
        slot.Attach(open);
        slot.Attach(open); // every activation attaches again

        Assert.Equal(["a"], opened);
    }

    // Slice 766 item 6: the grown-up gate comes first, then the confirm, then the hand-back; the loading wait covers only the network call.
    [Fact]
    public void The_gate_comes_before_the_confirm_and_the_confirm_before_the_hand_back()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string press = Body(source, "async Task GateThenActAsync");
        string act = Body(source, "async Task ActAfterGateAsync");

        Assert.Contains("await GateThenActAsync(language);", Body(source, "async void OnConnectClicked"));
        AssertInOrder(press, "SonosResult.WaitingHostOf(this)", "await PassGateAsync()");
        AssertInOrder(press, "await PassGateAsync()", "await ActAfterGateAsync(language)");
        Assert.Equal(1, source.Split("await ActAfterGateAsync(").Length - 1); // nothing acts without the gate
        Assert.Contains("await ConnectAsync(language)", act);
        Assert.Contains("await OpenSonosAsync(pending)", act);
        Assert.DoesNotContain("_gate.RequestAsync", Body(source, "async Task OpenSonosAsync"));
        Assert.DoesNotContain("_gate.RequestAsync", Body(source, "async Task ConnectAsync"));
        Assert.Contains("_wait.RunAsync(WaitStage.GettingFile, AppResources.SonosLink_Connecting, canCancel: true, token => PlanAndConnectAsync(language, paidBooksOn, token))", Body(source, "async Task ConnectAsync"));
    }

    // Slice 771 part C1: the store is asked first and awaited whole, the link is never resent without a proof, and a read that is not interactive is the one used.
    [Fact]
    public void The_store_is_read_whole_before_the_confirm_and_no_confirm_is_resent_without_a_proof()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string plan = Body(source, "async Task<ConnectResult> PlanAndConnectAsync");

        AssertInOrder(plan, "_purchases.ReadPlanForSonosAsync(cancel)", "SonosPlus.StepFor(paidBooksOn, plan.Answer)");
        AssertInOrder(plan, "if (step != SonosConnectStep.Send)", "SendConfirmAsync(language, proof, claim, cancel)");
        Assert.DoesNotContain("RefreshLastListedAsync", source);
        Assert.DoesNotContain("linking without it", source);
        Assert.DoesNotContain("SonosLink_FreeOnly", source);
        Assert.Equal(1, source.Split("SendConfirmAsync(language,").Length - 1);
        string purchases = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Purchases", "BookPurchases.cs")).ReplaceLineEndings("\n");
        Assert.Contains("ReadCoreAsync(listed ?? [], restore: false, interactive: false, cancel, subscriptionOnly: listed is null)", Body(purchases, "async Task<SonosPlanRead> ReadPlanForSonosAsync"));
    }

    [Fact]
    public void Cancel_and_the_loading_state_cover_the_store_read_and_the_confirm_together()
    {
        string connect = Body(App("SonosLinkPage.xaml.cs"), "async Task ConnectAsync");

        Assert.Contains("canCancel: true", connect);
        AssertInOrder(connect, "catch (OperationCanceledException)", "Log(\"cancelled\");");
    }

    [Fact]
    public void Plus_is_offered_only_after_the_gate_and_the_trip_keeps_the_code_and_language()
    {
        string source = App("SonosLinkPage.xaml.cs");

        Assert.Contains("await GoToPlusAsync(language)", Body(source, "async Task ActAfterGateAsync"));
        Assert.Equal(1, source.Split("await GoToPlusAsync(").Length - 1);
        string trip = Body(source, "async Task GoToPlusAsync");
        AssertInOrder(trip, "SonosPlusTrip.Begin(_code, language);", "Navigation.PopAsync");
        AssertInOrder(trip, "StorePage.RequestPlans();", "_mode.SelectTab(CornerTab.Store);");
        Assert.DoesNotContain("host.Finish", trip); // the Sonos app's waiting activity is not ended by the trip
        Assert.Contains("SonosPlusTrip.Take(code)", Body(source, "public void Load"));
        Assert.Contains("LanguagePicker.SelectedIndex", Body(source, "public void Load"));
    }

    // Review high #1 to #4 of Slice 771 C: the passed gate unlocks the shelf before the Store tab is picked, the time left shows before the confirm, a trip dies by itself, and the Sonos activity is kept by the trip.
    [Fact]
    public void The_trip_unlocks_the_shelf_before_the_store_tab_is_picked()
    {
        string trip = Body(App("SonosLinkPage.xaml.cs"), "async Task GoToPlusAsync");

        AssertInOrder(trip, "_mode.Enter();", "_mode.SelectTab(CornerTab.Store);");
    }

    [Fact]
    public void The_time_left_shows_after_the_store_read_and_before_the_confirm_is_sent()
    {
        string plan = Body(App("SonosLinkPage.xaml.cs"), "async Task<ConnectResult> PlanAndConnectAsync");

        AssertInOrder(plan, "ReadPlanForSonosAsync(cancel)", "ShowTimeLeft(plan,");
        AssertInOrder(plan, "ShowTimeLeft(plan,", "SendConfirmAsync(language, proof, claim, cancel)");
    }

    // Review medium #1: the page closes at once after a link, so the time left comes from a quiet read when the page shows, with no wait overlay and nothing sent.
    [Fact]
    public void The_time_left_is_read_quietly_when_the_page_shows_and_only_while_paid_books_are_on()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string appearing = Body(source, "protected override void OnAppearing");
        string quiet = Body(source, "async Task ShowTimeLeftOnOpenAsync");

        Assert.Contains("SonosPlus.PaidBooksOn(_sales.ConfigKnown, _sales.Enabled)", appearing);
        Assert.Contains("BackgroundWork.Run(FallbackArea.Store, ShowTimeLeftOnOpenAsync", appearing);
        Assert.Contains("_timeLeftAsked = true;", appearing);
        AssertInOrder(quiet, "ReadPlanForSonosAsync(CancellationToken.None)", "ShowTimeLeft(plan");
        Assert.DoesNotContain("_wait.", quiet);
        Assert.DoesNotContain("SendConfirmAsync", quiet);
    }

    [Fact]
    public void A_trip_nobody_comes_back_from_ends_by_itself_and_keeps_the_sonos_activity_for_the_press()
    {
        string source = App("SonosLinkPage.xaml.cs");

        Assert.Contains("DateTimeOffset.UtcNow - _begun < Lifetime", source);
        AssertInOrder(Body(source, "public static void Return"), "Pending", "SonosLinkRouter.Reopen(code)");
        Assert.Contains("SonosPlusTrip.Begin(_code, language, _sonosHost);", Body(source, "async Task GoToPlusAsync"));
        Assert.Contains("SonosResult.WaitingHostOf(this) ?? _tripHost", Body(source, "async Task GateThenActAsync"));
    }

    [Fact]
    public void Closing_the_plus_page_gives_the_connect_page_back_and_a_trip_that_never_opens_the_page_ends()
    {
        string plans = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "StorePage.Plans.cs")).ReplaceLineEndings("\n");
        string watch = Body(plans, "private void WatchSonosTrip");

        Assert.Contains("_plusOpen || MemberSheetView.IsVisible", watch);
        Assert.Contains("SonosPlusTrip.Return();", watch);
        Assert.Contains("SonosPlusTrip.Cancel();", watch);
        AssertInOrder(plans, "OpenPlusPage(DinoReader.Core.StoreUsage.FromPlansLink);", "WatchSonosTrip();");
    }

    [Fact]
    public void The_page_counts_each_plus_step_once_and_Windows_sends_the_grown_up_to_the_phone()
    {
        string source = App("SonosLinkPage.xaml.cs");

        foreach (string action in new[] { "PlusOffered", "PlusOpened", "PlusTaken", "PlusLeft", "StoreNotReached", "PlusRefused", "ReconnectShown" })
        {
            Assert.Contains($"UiScreenActions.{action}", source);
        }

        AssertInOrder(source, "#if WINDOWS", "AppResources.SonosPlus_PhoneOnly");
        Assert.DoesNotMatch(@"(?m)^\s*(this\.|LinkRoot\.)?FlowDirection\s*=", source); // Slice 96: the page and its layout never mirror; only its texts take a direction (DirectTexts)
    }

    [Fact]
    public void No_proof_claim_or_link_code_reaches_a_log_or_an_event()
    {
        string source = App("SonosLinkPage.xaml.cs");

        foreach (string line in source.Split('\n').Where(l => l.Contains("Log(") || l.Contains("ScreenOf(")).Select(l => l.Split("//")[0])) // the code of the call, not its comment
        {
            Assert.DoesNotContain("proof", line, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("_code", line);
            Assert.DoesNotContain("claim", line, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void A_gate_that_is_left_sends_no_confirm_and_a_failed_hand_back_keeps_its_callback_for_a_retry()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string gate = Body(source, "async Task<bool> PassGateAsync");
        string press = Body(source, "async Task GateThenActAsync");

        AssertInOrder(gate, "await _gate.RequestAsync(Navigation, GateOrigin.Other)", "return false;");
        AssertInOrder(press, "if (!await PassGateAsync())", "return;");
        string open = Body(source, "async Task OpenSonosAsync");
        AssertInOrder(open, "_pendingCallback = callback;", "_pendingCallback = null;"); // cleared only after the return worked
        Assert.DoesNotContain("SendConfirmAsync", open);
    }

    // The shelf can lock between two presses (a failed confirm, the phone put down), so a passed gate is never remembered.
    [Fact]
    public void Every_press_asks_the_gate_unless_grown_up_mode_is_on_and_no_passed_gate_is_remembered()
    {
        string source = App("SonosLinkPage.xaml.cs");

        Assert.DoesNotContain("_gatePassed", source);
        Assert.Contains("if (_mode.IsGrownUp || await _gate.RequestAsync(Navigation, GateOrigin.Other))", Body(source, "async Task<bool> PassGateAsync"));
    }

    [Fact]
    public void A_callback_address_nothing_opens_keeps_the_callback_and_the_page()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string route = Body(source, "async Task<bool> OpenCallbackAsync");
        string open = Body(source, "async Task OpenSonosAsync");
        string failed = Body(source, "void ShowNotOpened");

        AssertInOrder(route, "if (await Launcher.Default.OpenAsync(callback))", "return true;");
        string whenFalse = route[route.IndexOf("return true;", StringComparison.Ordinal)..route.IndexOf("catch (Exception ex)", StringComparison.Ordinal)];
        Assert.Contains("ShowNotOpened(", whenFalse);
        Assert.DoesNotContain("CallbackOpened", whenFalse);
        AssertInOrder(route, "catch (Exception ex)", "return false;");
        Assert.Contains("ShowError(AppResources.SonosPlus_NotOpened, marker);", failed);
        Assert.Contains("ConnectButton.Text = Directed(AppResources.SonosLink_TryAgain);", failed);
        AssertInOrder(open, "#endif\n\t\tif (!await OpenCallbackAsync(callback))\n\t\t{\n\t\t\treturn;", "_pendingCallback = null;\n\t\t_done = true;");
    }

    // Slice 771c: when only the Sonos app could not be opened or given the result, the line says that, never that Dino's server was not reached.
    [Fact]
    public void A_sonos_app_that_could_not_be_opened_is_not_told_as_an_unreached_server()
    {
        string source = App("SonosLinkPage.xaml.cs");

        foreach (string signature in new[] { "void ShowNotOpened", "async Task<bool> ReturnResultAsync" })
        {
            string body = Body(source, signature);
            Assert.Contains("ShowError(AppResources.SonosPlus_NotOpened", body);
            Assert.DoesNotContain("SonosLink_Failed", body);
        }

        Assert.Equal(22, RuleSets.Codes.Count);
        Assert.All(RuleSets.Codes, code => Assert.Contains("name=\"SonosPlus_NotOpened\"", App("Resources", "Strings", "Features", code == "en" ? "SonosPlus.resx" : $"SonosPlus.{code}.resx")));
    }

    // Slice 771c: the app holds no auto-renew flag, so the Connect page never says a plan renews.
    [Fact]
    public void The_connect_page_never_says_a_plan_renews()
    {
        string page = App("SonosLinkPage.xaml.cs") + App("SonosLinkPage.xaml");

        Assert.DoesNotContain("Sub_StateRenews", page);
        Assert.DoesNotContain("SubscriptionStateLine", page);
    }

    // Slice 771c D11: a Persian or Arabic number right after a Latin name joins the name's left-to-right run ("Dino Plus: ۲۳" puts the 23 on the wrong side), so a word of the language stands between them.
    [Theory]
    [InlineData("fa")]
    [InlineData("ar")]
    public void A_right_to_left_page_string_puts_no_number_after_a_latin_name(string language)
    {
        (string Name, string Value)[] texts = new[]
        {
            App("Resources", "Strings", "AppResources." + language + ".resx"),
            App("Resources", "Strings", "Features", $"SonosPlus.{language}.resx"),
        }
            .SelectMany(file => XDocument.Parse(file).Root!.Elements("data"))
            .Select(data => (Name: data.Attribute("name")!.Value, data.Element("value")!.Value))
            .Where(text => text.Name.StartsWith("SonosPlus_", StringComparison.Ordinal) || text.Name.StartsWith("SonosLink_", StringComparison.Ordinal))
            .ToArray();

        Assert.Contains(texts, text => text.Name == "SonosPlus_DaysLeft");
        Assert.Contains(texts, text => text.Name == "SonosLink_Title");
        Regex numberAfterLatin = new(@"[A-Za-z][\s\p{P}]*(\p{Nd}|\{\d)");
        Assert.Empty(texts.Where(text => numberAfterLatin.IsMatch(text.Value)));
    }

    // Slice 771c: the last day's words hold for a renewing and a cancelled plan alike.
    [Fact]
    public void The_last_day_speaks_of_the_current_period()
    {
        Assert.Contains("<value>Your current Dino Plus period ends today.</value>", App("Resources", "Strings", "Features", "SonosPlus.resx"));
    }

    // Slice 771c: the Connect page draws the end the Worker had confirmed before its own read, so the last day still shows.
    [Fact]
    public void The_plan_read_keeps_the_end_confirmed_before_it()
    {
        string read = Body(App("Purchases", "BookPurchases.cs"), "async Task<SonosPlanRead> ReadPlanForSonosAsync");

        AssertInOrder(read, "SubscriptionRecord? held = subscription.Record;", "await ReadCoreAsync(");
        AssertInOrder(read, "await ReadCoreAsync(", "SonosPlus.WithConfirmedEnd(held, subscription.Record)");
    }

    // Slice 771c: the pretend plan's end is the one given (a shorter one too) and is confirmed, as the Worker confirms a real one.
    [Fact]
    public void The_pretend_plan_drops_a_later_end_before_the_read_and_confirms_its_own_after_it()
    {
        string hook = Body(App("Testing", "DinoTestCommands.Purchases.cs"), "async Task FakeSubscriptionAsync");

        AssertInOrder(hook, "ForgetLaterPretendEnd(kept, truth);", "await sales.Purchases.RefreshAsync(");
        AssertInOrder(hook, "await sales.Purchases.RefreshAsync(", "ConfirmPretendEnd(kept, readBefore, truth, renew);");
        Assert.Contains("PurchasesHookPlan.PeriodOf(", hook);
    }

    [Fact]
    public void The_handback_is_counted_once_when_the_return_starts_before_either_route()
    {
        string open = Body(App("SonosLinkPage.xaml.cs"), "async Task OpenSonosAsync");

        AssertInOrder(open, "UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.Handback);", "ReturnResultAsync(sonosHost, handBack)");
        AssertInOrder(open, "UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.Handback);", "OpenCallbackAsync(callback)");
        Assert.Contains("if (!_handbackCounted)", open);
    }

    // Review finding 2: how the hand-over to Sonos ended is counted, one count per ending.
    [Fact]
    public void A_returned_result_is_counted_after_the_activity_is_told_to_finish()
    {
        string body = Body(App("SonosLinkPage.xaml.cs"), "async Task<bool> ReturnResultAsync");

        AssertInOrder(body, "host.Finish();", "UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultReturned);");
    }

    // Slice 823: Back with a Sonos app waiting answers "cancelled" (result first, then leave, then finish, then the count) and a finished or plain Back is untouched.
    [Fact]
    public void Back_with_a_waiting_sonos_app_sets_the_cancelled_result_before_the_finish_and_counts_it()
    {
        string body = Body(App("SonosLinkPage.xaml.cs"), "async Task CancelToSonosAsync");

        AssertInOrder(body, "SonosResult.SetCancelled(host);", "await LeaveBeforeFinishAsync();");
        AssertInOrder(body, "await LeaveBeforeFinishAsync();", "host.Finish();");
        AssertInOrder(body, "host.Finish();", "UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultCancelled);");
        Assert.Equal(1, body.Split("UiScreenActions.ResultCancelled").Length - 1);
        Assert.Contains("Result.Canceled", App("Platforms", "Android", "SonosResult.android.cs"));
    }

    [Fact]
    public void Back_keeps_the_base_behaviour_without_a_waiting_sonos_app_while_connecting_and_after_a_finished_link()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string back = Body(source, "protected override bool OnBackButtonPressed");
        string take = Body(source, "bool TryCancelToSonos");

        AssertInOrder(back, "TryCancelToSonos()", "return base.OnBackButtonPressed();");
        AssertInOrder(take, "if (_cancelling)", "if (_connecting || _done || WaitingSonosHost() is not { } host)");
        Assert.Contains("return false;", take);
        Assert.Contains("SonosResult.WaitingHostOf(this) ?? _tripHost", Body(source, "Activity? WaitingSonosHost"));
    }

    [Fact]
    public void The_plus_trip_and_the_pops_after_a_finished_link_do_not_cancel()
    {
        string source = App("SonosLinkPage.xaml.cs");

        Assert.DoesNotContain("ResultCancelled", Body(source, "async Task GoToPlusAsync"));
        Assert.DoesNotContain("ResultCancelled", Body(source, "async Task LeavePageAsync"));
        Assert.DoesNotContain("ResultCancelled", Body(source, "async Task<bool> ReturnResultAsync"));
        Assert.DoesNotContain("OnDisappearing", source);
    }

    [Fact]
    public void A_cancel_that_fails_still_leaves_the_page()
    {
        string body = Body(App("SonosLinkPage.xaml.cs"), "async Task CancelToSonosAsync");

        AssertInOrder(body, "catch (Exception ex)", "// no-fallback:");
        AssertInOrder(body, "// no-fallback:", "await LeaveBeforeFinishAsync();");
    }

    [Fact]
    public void A_result_that_could_not_be_returned_is_counted()
    {
        string body = Body(App("SonosLinkPage.xaml.cs"), "async Task<bool> ReturnResultAsync");

        AssertInOrder(body, "catch (Exception ex)", "UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultFailed);");
    }

    // Slice 780: the result is set before the page leaves, so a page that cannot leave must not keep the activity open.
    [Fact]
    public void A_page_that_cannot_leave_after_the_result_was_set_still_finishes_the_activity()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string body = Body(source, "async Task<bool> ReturnResultAsync");
        string leave = Body(source, "async Task LeaveBeforeFinishAsync");

        Assert.Matches(@"SonosResult\.Set\(host, handBack\);\s+await LeaveBeforeFinishAsync\(\);\s+host\.Finish\(\);", body);
        Assert.DoesNotContain("PopAsync", body);
        AssertInOrder(leave, "await LeavePageAsync(animated: false);", "catch (Exception ex)");
        Assert.DoesNotContain("throw", leave);
    }

    // Slice 780: a refusal by the system and a throw both end in ShowNotOpened, which counts each once, outside any platform block.
    [Fact]
    public void A_callback_address_that_could_not_be_opened_is_counted_on_every_platform()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string route = Body(source, "async Task<bool> OpenCallbackAsync");

        Assert.Contains("UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.CallbackFailed);", Body(source, "void ShowNotOpened"));
        Assert.Equal(2, route.Split("ShowNotOpened(").Length - 1);
        AssertInOrder(route, "ShowNotOpened(\"sonos not opened: nothing takes the address\")", "catch (Exception ex)");
        AssertInOrder(route, "catch (Exception ex)", "ShowNotOpened($\"sonos not opened");
        Assert.Equal(1, source.Split("UiScreenActions.CallbackFailed").Length - 1);
        Assert.DoesNotContain("#if", route + Body(source, "void ShowNotOpened"));
    }

    [Fact]
    public void An_opened_callback_address_is_counted_on_every_platform()
    {
        string source = App("SonosLinkPage.xaml.cs");
        string body = Body(source, "async Task<bool> OpenCallbackAsync");

        AssertInOrder(body, "if (await Launcher.Default.OpenAsync(callback))", "UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.CallbackOpened);");
        AssertInOrder(Body(source, "async Task OpenSonosAsync"), "#endif\n", "await OpenCallbackAsync(callback)"); // outside the Android-only block
    }

    // Slice 771c D8: many of the page's texts begin with "Sonos" or "Dino Plus", so their direction comes from the app language, never from the first letter; only the texts take it, the layout stays.
    [Fact]
    public void Every_text_of_the_connect_page_takes_its_direction_from_the_app_language()
    {
        XDocument xaml = XDocument.Parse(App("SonosLinkPage.xaml"));
        string directed = Body(App("SonosLinkPage.xaml.cs"), "void DirectTexts");

        foreach (XElement text in xaml.Descendants().Where(element => element.Name.LocalName is "Label" or "Button"))
        {
            string? name = text.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == "Name")?.Value;
            Assert.True(name is not null, $"a text with no x:Name takes no direction: {(string?)text.Attribute("Text")}");
            Assert.Matches($@"\b{name}\b", directed);
        }

        Assert.Contains("FlowDirection direction = UiFlow.ForAppLanguage;", directed);
        Assert.Contains("UiCulture.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight", App("UiCulture.cs")); // Slice 838 part B: the rule moved to UiFlow
        Assert.DoesNotContain("FlowDirection=", App("SonosLinkPage.xaml"));
    }

    // Slice 771c D8: Android takes a text's paragraph direction from its first strong letter even when the label is right to left, so each text is also wrapped in the app's right-to-left isolate.
    [Fact]
    public void Every_text_the_connect_page_writes_goes_through_the_right_to_left_isolate()
    {
        string page = App("SonosLinkPage.xaml.cs");

        Assert.Contains("UiFlow.Directed(text)", page);
        Assert.Contains("UiCulture.IsRightToLeft ? LanguageCard.RtlIsolate + text + LanguageCard.PopDirection : text", App("UiCulture.cs")); // Slice 838 part B: the rule moved to UiFlow
        Assert.DoesNotMatch(@"\.Text = (?!Directed\()", page);
    }

    // Slice 771 G1: a callback with no state returns a result without the state extra, in every build.
    [Fact]
    public void A_result_without_a_state_leaves_the_state_extra_out()
    {
        string set = Body(App("Platforms", "Android", "SonosResult.android.cs"), "void Set(Activity host, SonosHandBack handBack)");

        Assert.Matches(@"if \(handBack\.State is \{ \} state\)\s+\{\s+result\.PutExtra\(SonosLink\.StateExtra, state\);", set);
        Assert.Single(Regex.Matches(set, "StateExtra"));
    }

    // Slice 771c D9: the device's culture writes no date on this page.
    [Fact]
    public void The_connect_page_writes_dates_and_counts_in_the_app_language()
    {
        string page = App("SonosLinkPage.xaml.cs");

        Assert.DoesNotContain("SubscriptionCardText.RenewsOn", page);
        Assert.Contains("SonosPlus.ShownDate(date, AppResources.Culture, TimeZoneInfo.Local)", page);
        Assert.Contains("SonosPlus.ShownCount(left.Days, AppResources.Culture)", page);
    }

    // Review finding 1: the window attaches its handler on Window.Created, which base.OnPostCreate raises. In OnCreate the first, hidden window's handler is still the attached one.
    [Fact]
    public void A_link_that_started_an_activity_is_handed_over_after_its_window_is_created()
    {
        string source = MainActivity();

        Assert.DoesNotContain("SonosLinkRouter.Receive", Body(source, "void OnCreate(Bundle? savedInstanceState)"));
        string posted = Body(source, "void OnPostCreate(Bundle? savedInstanceState)");
        AssertInOrder(posted, "base.OnPostCreate(savedInstanceState);", "SonosLinkRouter.Receive(Intent?.DataString);");
        AssertInOrder(posted, "if (savedInstanceState is null && !LaunchedFromHistory)", "SonosLinkRouter.Receive(Intent?.DataString);");
    }
}
