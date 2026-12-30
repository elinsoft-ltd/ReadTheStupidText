// Run: node --test worker/sonos-fault-usage.test.mjs (Slice 479 B2: Sonos linking steps and faults counted in dino_usage, with nothing that names a home).
import test from "node:test";
import assert from "node:assert/strict";

import { SonosAction } from "./sonos-soap.ts";
import { LinkStep, REFUSAL_REASONS, RefusalReason, RefusedCall, ReportSkip, faultEvent, linkRefusalEvent, linkStepEvent, recordLinkRefusal, recordLinkStep, recordReportSkip, recordSonosFault, reportSkipEvent } from "./sonos-fault-usage.ts";

const REQUEST = new Request("https://dino.test/sonos", { method: "POST" });
const NOW = new Date("2026-12-10T10:00:00Z");

function usageOf({ enabled = true, throwing = false } = {}) {
  const points = [];
  const deferred = [];
  const dataset = { writeDataPoint: (point) => (throwing ? (() => { throw new Error("boom"); })() : points.push(point)) };
  return { points, deferred, usage: { dataset, telemetryEnabled: async () => enabled, defer: (work) => deferred.push(work) } };
}

test("a link step is one sonos_link row with the step as detail and the confirm's app version", () => {
  const event = linkStepEvent(LinkStep.ConfirmOk, "1.2.3", NOW);
  assert.equal(event.name, "sonos_link");
  assert.equal(event.platform, "sonos");
  assert.equal(event.detail, "confirm_ok");
  assert.equal(event.version, "1.2.3");
  assert.equal(event.book, "");
  assert.equal(event.day, "2026-12-10");
});

test("an app version that is not a dotted number is dropped", () => {
  for (const bad of [null, "", "abc", "1.2.3; drop", "household-1"]) assert.equal(linkStepEvent(LinkStep.AppLink, bad, NOW).version, "");
});

test("a link step from a 99.0.0 test build writes and forwards nothing (Slice 639)", async () => {
  const { points, usage } = usageOf();
  const forwarded = [];
  const teed = { ...usage, tee: (written) => forwarded.push(...written) };
  assert.equal(await recordLinkStep(teed, LinkStep.ConfirmRefused, REQUEST, "99.0.0", NOW), false);
  assert.equal(points.length, 0);
  assert.equal(forwarded.length, 0);
  assert.equal(await recordLinkStep(teed, LinkStep.ConfirmOk, REQUEST, "99.0.1", NOW), true);
  assert.equal(points.length, 1);
});

test("a fault is one sonos_fault row: code, a colon, the SOAP method", () => {
  const event = faultEvent("Client.AuthTokenExpired", "getMetadata", NOW);
  assert.equal(event.name, "sonos_fault");
  assert.equal(event.detail, "Client.AuthTokenExpired:getMetadata");
  assert.equal(event.version, "");
});

test("a method that is not plain letters is counted as unparsed, never copied", () => {
  for (const bad of [null, "get Metadata", "x".repeat(41), "<script>", "Sonos_HOME_ONE_abc123"]) assert.equal(faultEvent("Server.ServiceUnknownError", bad, NOW).detail, "Server.ServiceUnknownError:unparsed");
});

test("a real SMAPI action this service does not answer is named, other names stay unparsed", () => {
  assert.equal(faultEvent("Server.ServiceUnknownError", "rateItem", NOW).detail, "Server.ServiceUnknownError:rateItem");
  for (const bad of ["RateItem", "rateitem", "rateItem2", ""]) assert.equal(faultEvent("Server.ServiceUnknownError", bad, NOW).detail, "Server.ServiceUnknownError:unparsed");
});

test("every answered action is in the list and the list holds the 29 WSDL actions", () => {
  for (const name of Object.values(SonosAction)) assert.equal(faultEvent("X", name, NOW).detail, `X:${name}`);
  const wsdl = "getSessionId getMetadata getExtendedMetadata getExtendedMetadataText getUserInfo rateItem search getMediaMetadata getMediaURI createItem deleteItem getScrollIndices getLastUpdate reportStatus setPlayedSeconds reportPlaySeconds reportPlayStatus reportAccountAction getAppLink getDeviceLinkCode getDeviceAuthToken refreshAuthToken getContentKey createContainer addToContainer renameContainer deleteContainer removeFromContainer reorderContainer".split(" ");
  assert.equal(wsdl.length, 29);
  for (const name of wsdl) assert.equal(faultEvent("X", name, NOW).detail, `X:${name}`);
});

test("recording writes one data point, hands the work to defer, and returns true", async () => {
  const { points, deferred, usage } = usageOf();
  const written = await recordLinkStep(usage, LinkStep.TokenRetry, REQUEST, null, NOW);
  assert.equal(written, true);
  assert.equal(points.length, 1);
  assert.equal(deferred.length, 1);
  assert.ok(points[0].blobs.includes("sonos_link") && points[0].blobs.includes("token_retry"));
});

test("a fault row carries no household, token or link code", async () => {
  const { points, usage } = usageOf();
  await recordSonosFault(usage, "Client.AuthTokenExpired", "getMetadata", REQUEST, NOW);
  assert.equal(points.length, 1);
  assert.ok(points[0].blobs.includes("Client.AuthTokenExpired:getMetadata"));
});

test("with telemetry off, no dataset or no usage, nothing is written", async () => {
  const off = usageOf({ enabled: false });
  assert.equal(await recordLinkStep(off.usage, LinkStep.AppLink, REQUEST), false);
  assert.equal(off.points.length, 0);
  assert.equal(await recordSonosFault({ dataset: undefined, telemetryEnabled: async () => true }, "x", "y", REQUEST), false);
  assert.equal(await recordSonosFault(undefined, "x", "y", REQUEST), false);
});

test("a refused link is one sonos_link row `refused:<call>:<reason>`, only for a pair on the closed list (Slice 766 item 7)", async () => {
  for (const [call, reasons] of Object.entries(REFUSAL_REASONS)) {
    for (const reason of reasons) {
      const event = linkRefusalEvent(call, reason, "1.2.3", NOW);
      assert.equal(event.name, "sonos_link");
      assert.equal(event.platform, "sonos");
      assert.equal(event.detail, `refused:${call}:${reason}`);
      assert.equal(event.version, "1.2.3");
    }
  }
  assert.deepEqual(Object.keys(REFUSAL_REASONS), Object.values(RefusedCall));
  assert.equal(linkRefusalEvent(RefusedCall.Token, RefusalReason.NoState, null, NOW), null, "a reason another call owns");
  assert.equal(linkRefusalEvent("getMetadata", RefusalReason.BadRequest, null, NOW), null);
  assert.equal(linkRefusalEvent(RefusedCall.Confirm, "https://sonos.com/x?state=1", null, NOW), null, "free text is never copied");
});

test("a refusal is written once in production, with no version dropped for a plain build, and nothing for a 99.0.0 test build or with telemetry off", async () => {
  const { points, deferred, usage } = usageOf();
  assert.equal(await recordLinkRefusal(usage, RefusedCall.AppLink, RefusalReason.NoState, REQUEST, null, NOW), true);
  assert.equal(points.length, 1);
  assert.equal(deferred.length, 1);
  assert.ok(points[0].blobs.includes("refused:app_link:no_state"));
  assert.equal(await recordLinkRefusal(usage, RefusedCall.Confirm, RefusalReason.UnknownLink, REQUEST, "99.0.0", NOW), false);
  assert.equal(await recordLinkRefusal(usageOf({ enabled: false }).usage, RefusedCall.Confirm, RefusalReason.UnknownLink, REQUEST, null, NOW), false);
  assert.equal(await recordLinkRefusal({ dataset: undefined, telemetryEnabled: async () => true }, RefusedCall.Confirm, RefusalReason.UnknownLink, REQUEST), false, "no dataset (workers.dev, tests): production only");
  assert.equal(points.length, 1);
});

test("Slice 771 F3: a skipped play report is one sonos_fault row with a reason on the closed list, only with telemetry on", async () => {
  for (const reason of Object.values(ReportSkip)) {
    const event = reportSkipEvent(reason, NOW);
    assert.deepEqual([event.name, event.platform, event.detail, event.book, event.language, event.version], ["sonos_fault", "sonos", `report_skipped:${reason}`, "", "", ""]);
    const { usage, points } = usageOf();
    assert.equal(await recordReportSkip(usage, reason, REQUEST, NOW), true);
    assert.equal(points.length, 1);
    assert.ok(points[0].blobs.includes(`report_skipped:${reason}`));
  }
  assert.equal(reportSkipEvent("track:en:1", NOW), null, "free text is never copied");
  assert.equal(await recordReportSkip(usageOf().usage, "track:en:1", REQUEST, NOW), false);
  assert.equal(await recordReportSkip(usageOf({ enabled: false }).usage, ReportSkip.TooShort, REQUEST, NOW), false);
});

test("a failing dataset or a failing switch never throws", async () => {
  assert.equal(await recordLinkStep(usageOf({ throwing: true }).usage, LinkStep.Refresh, REQUEST), false);
  const broken = { dataset: { writeDataPoint: () => {} }, telemetryEnabled: async () => { throw new Error("r2 down"); } };
  assert.equal(await recordSonosFault(broken, "Server.ServiceUnavailable", "getMetadata", REQUEST), false);
});

test("Slice 771 B4: the Plus-rule refusals and the reconnect steps are on the closed lists and write a reason name only", async () => {
  const details = [
    [RefusedCall.Confirm, RefusalReason.NoPlan, "refused:confirm:no_plan"],
    [RefusedCall.Token, RefusalReason.ThreeMonths, "refused:token:three_months"],
    [RefusedCall.Browse, RefusalReason.ThreeMonths, "refused:browse:three_months"],
    [RefusedCall.Play, RefusalReason.NoProof, "refused:play:no_proof"],
    [RefusedCall.Play, RefusalReason.Ended, "refused:play:ended"],
    [RefusedCall.Play, RefusalReason.ThreeMonths, "refused:play:three_months"],
    [RefusedCall.Play, RefusalReason.StoreNotReached, "refused:play:store_not_reached"],
  ];
  for (const [call, reason, detail] of details) {
    const { usage, points } = usageOf();
    assert.equal(await recordLinkRefusal(usage, call, reason, REQUEST, null, NOW), true, detail);
    assert.ok(points[0].blobs.includes(detail), detail);
  }
  assert.equal(linkRefusalEvent(RefusedCall.Browse, RefusalReason.NoPlan, null, NOW), null, "a pair off the list writes nothing");
  assert.equal(linkStepEvent(LinkStep.ReconnectAsked, null, NOW).detail, "reconnect_asked");
  assert.equal(linkStepEvent(LinkStep.ReconnectDone, null, NOW).detail, "reconnect_done");
});
