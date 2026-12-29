// Run: node --test tools/crashes/report.test.mjs
import test from "node:test";
import assert from "node:assert/strict";
import { mkdirSync, mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";

import { spawn, spawnSync } from "node:child_process";

import { crashSourceOf, EXIT_TIMEOUT, killChildren, trackChild,appleCrashTime, appleCrashVersion, buildReport, daysSince, formatSummary, pairUncleanExits, parseArgs, progress, readAppleCrashes, readPlayCrashes, resolveTimeoutSeconds, startWatchdog } from "./report.mjs";

const log = (time, version) => `Incident Identifier: x\nDate/Time:         ${time}\nVersion:           ${version} (20261101.9)\n`;
const exit = (minute, version = "1.88.0", platform = "ios", extra = {}) => ({ app: "dino", platform, version, channel: "testflight", kind: "unclean_exit", exceptionType: "unclean_exit", message: "m", stack: "", logTail: "", minute, ...extra });
const apple = (time, version = "1.88.0") => ({ source: "apple", time: Date.parse(time), version, text: "{}" });

test("arguments accept -App/-Since and --app/--since, and refuse an unknown app or a bad date", () => {
  const now = new Date("2026-11-14T12:00:00Z");
  assert.deepEqual(parseArgs(["-App", "dino", "-Since", "2026-11-01"], now), { app: "dino", since: "2026-11-01" });
  assert.equal(parseArgs(["--app", "rtst"], now).since, "2026-11-08");
  assert.throws(() => parseArgs(["-App", "x"], now), /Usage/);
  assert.throws(() => parseArgs(["-App", "dino", "-Since", "11/1"], now), /YYYY-MM-DD/);
  assert.equal(daysSince("2026-11-01", now), 14);
});

test("an Apple log's time and version are read from the text and the .ips forms", () => {
  assert.equal(appleCrashTime(log("2026-11-01 10:02:03.123 +0100", "1.88.0")), Date.parse("2026-11-01T10:02:03+01:00"));
  assert.equal(appleCrashTime('{"captureTime":"2026-11-01 10:02:03.00 +0000"}'), Date.parse("2026-11-01T10:02:03Z"));
  assert.equal(appleCrashVersion(log("x", "1.88.0")), "1.88.0");
  assert.equal(appleCrashTime("nothing"), null);
});

test("each unclean exit is paired with the closest crash of its platform and version, and a crash is used once", () => {
  const reports = [exit("2026-11-01T10:10Z"), exit("2026-11-01T10:20Z")];
  const crashes = [apple("2026-11-01T10:05:00Z"), apple("2026-11-01T10:18:00Z"), apple("2026-11-01T10:09:00Z", "1.73.1")];
  const pairs = pairUncleanExits(reports, crashes);
  assert.equal(pairs[0].crash, crashes[0]);
  assert.equal(pairs[0].diffMinutes, 5);
  assert.equal(pairs[1].crash, crashes[1]);
});

test("a crash of another version, another platform or more than 24 hours away is not paired", () => {
  const far = apple("2026-10-30T10:00:00Z");
  const other = apple("2026-11-01T10:05:00Z", "1.73.1");
  const play = { source: "play", time: Date.parse("2026-11-01T10:05:00Z"), version: "42" };
  assert.equal(pairUncleanExits([exit("2026-11-01T10:10Z")], [far, other, play])[0].crash, null);
});

test("a Windows unclean exit has its own source and never pairs with a Play or Apple crash", () => {
  assert.equal(crashSourceOf("windows"), "windows");
  assert.equal(crashSourceOf("android"), "play");
  assert.equal(crashSourceOf("ios"), "apple");
  const play = { source: "play", time: Date.parse("2026-11-01T10:05:00Z"), version: "42" };
  assert.equal(pairUncleanExits([exit("2026-11-01T10:10Z", "1.88.0", "windows")], [play])[0].crash, null);
});

test("an Android unclean exit pairs with a Play report of the same versionCode, and with any when the report has no build", () => {
  const crash = { source: "play", time: Date.parse("2026-11-01T10:05:00Z"), version: "42" };
  assert.equal(pairUncleanExits([exit("2026-11-01T10:10Z", "1.88.0", "android", { build: "42" })], [crash])[0].crash, crash);
  assert.equal(pairUncleanExits([exit("2026-11-01T10:10Z", "1.88.0", "android", { build: "43" })], [crash])[0].crash, null);
  assert.equal(pairUncleanExits([exit("2026-11-01T10:10Z", "1.88.0", "android")], [crash])[0].crash, crash);
});

test("the whole report with stubbed pulls: pairing, symbolicated frames, and a step that did not run is named and fails the run", async () => {
  const root = mkdtempSync(join(tmpdir(), "rtst-report-test-"));
  const dirs = { ours: join(root, "ours"), apple: join(root, "apple"), play: join(root, "play") };
  Object.values(dirs).forEach((d) => mkdirSync(d, { recursive: true }));
  writeFileSync(join(dirs.ours, "a.json"), JSON.stringify(exit("2026-11-01T10:10Z")));
  writeFileSync(join(dirs.apple, "dino_tf_crashlog_1.json"), JSON.stringify({ data: { attributes: { logText: log("2026-11-01 10:05:00 +0000", "1.88.0") } } }));
  writeFileSync(join(dirs.play, "dino_errorReports_0.json"), JSON.stringify({ errorReports: [{ eventTime: "2026-11-01T09:00:00Z", reportText: "x", issue: "i1", appVersion: { versionCode: 42 } }] }));
  const { text, notRun } = await buildReport({ app: "dino", since: "2026-11-01" }, root, {
    pull: async (_args, _out, missing) => (missing.push("Play (pull-play.py): API not enabled yet"), dirs),
    symbolize: async () => "Method() at /src/File.cs:1:1",
  });
  assert.match(text, /unclean_exit 1\.88\.0 \(ios\).*matches the apple crash 5 min away/);
  assert.match(text, /Method\(\) at \/src\/File\.cs:1:1/);
  assert.match(text, /NOT RUN: Play \(pull-play\.py\): API not enabled yet/);
  assert.equal(notRun.length, 1);
  assert.equal(readAppleCrashes(dirs.apple).length, 1);
  assert.equal(readPlayCrashes(dirs.play)[0].version, "42");
});

test("the timeout is -Timeout, then REPORT_TIMEOUT_S, then 300 s, and a bad value is refused (Slice 660 item 12)", () => {
  assert.equal(resolveTimeoutSeconds({}, {}), 300);
  assert.equal(resolveTimeoutSeconds({}, { REPORT_TIMEOUT_S: "30" }), 30);
  assert.equal(resolveTimeoutSeconds({ timeout: "5" }, { REPORT_TIMEOUT_S: "30" }), 5);
  assert.throws(() => resolveTimeoutSeconds({ timeout: "0" }, {}), /positive number/);
  assert.throws(() => resolveTimeoutSeconds({ timeout: "soon" }, {}), /positive number/);
  assert.deepEqual(parseArgs(["-App", "dino", "-Timeout", "9"], new Date("2026-11-14T12:00:00Z")).timeout, "9");
});

test("a step is announced on stderr and the watchdog names the step that was running (Slice 660 item 12)", async () => {
  const lines = [];
  progress("Play (pull-play.py)", (line) => lines.push(line));
  assert.deepEqual(lines, ["[report] Play (pull-play.py)"]);
  const message = await new Promise((resolve) => startWatchdog(0.01, resolve));
  assert.match(message, /TIMEOUT: step "Play \(pull-play\.py\)" was still running after 0\.01 s/);
  assert.equal(EXIT_TIMEOUT, 2);
});

test("killChildren kills a tracked pull that is still running (Slice 660 item 12)", async () => {
  const child = spawn(process.execPath, ["-e", "setTimeout(() => {}, 60000)"]);
  const exited = new Promise((resolve) => child.once("exit", (code, signal) => resolve(signal ?? code)));
  trackChild(child);
  killChildren();
  assert.notEqual(await exited, 0);
});

test("the report script itself exits 2 with the step name when it passes its timeout (Slice 660 item 12)", () => {
  const root = mkdtempSync(join(tmpdir(), "rtst-report-timeout-"));
  const result = spawnSync(process.execPath, [join(import.meta.dirname, "report.mjs"), "-App", "dino", "-Out", root, "-Timeout", "0.05"], { encoding: "utf8", timeout: 60000 });
  assert.equal(result.status, EXIT_TIMEOUT);
  assert.match(result.stderr, /\[report\] /);
  assert.match(result.stderr, /TIMEOUT: step ".+" was still running after 0\.05 s/);
});

test("an iOS unclean-exit follow-up (its own kind) is not paired or listed as a second unclean exit (Slice 571)", () => {
  const followUp = exit("2026-11-01T10:10Z", "1.88.0", "ios", { kind: "unclean_followup", exceptionType: "unclean_followup" });
  assert.deepEqual(pairUncleanExits([followUp], [apple("2026-11-01T10:05:00Z")]), []);
});

test("the summary shows the last screen, minutes and memory warning under an unclean exit that has them, and nothing under an older one (Slice 720)", () => {
  const summary = (extra) => {
    const reports = [exit("2026-12-24T10:00Z", "1.170.0", "android", extra)];
    return formatSummary({ args: { app: "dino", since: "2026-12-24" }, reports, crashes: [], pairs: pairUncleanExits(reports, []), symbolized: new Map(), notRun: [] });
  };
  assert.match(summary({ lastScreen: "ReadingPage", minutesInUse: 12, memoryWarning: false }), /unclean_exit 1\.170\.0 .*\n\s+last screen ReadingPage, in use 12 min, memory warning no/);
  assert.doesNotMatch(summary({}), /last screen|in use|memory warning/);
});

test("the summary shows an unclean-exit follow-up on its unclean_exit line, never as a crash group of its own (Slice 571)", () => {
  const reports = [exit("2026-11-01T10:00Z"), exit("2026-11-01T10:10Z", "1.88.0", "ios", { kind: "unclean_followup", exceptionType: "unclean_followup", message: "exit counts: 1 abnormal" })];
  const text = formatSummary({ args: { app: "dino", since: "2026-11-01" }, reports, crashes: [], pairs: pairUncleanExits(reports, []), symbolized: new Map(), notRun: [] });
  assert.doesNotMatch(text, /\d+ x unclean_followup/);
  assert.match(text, /foreground exit counts \(follow-up at 2026-11-01T10:10Z\): exit counts: 1 abnormal/);
});
